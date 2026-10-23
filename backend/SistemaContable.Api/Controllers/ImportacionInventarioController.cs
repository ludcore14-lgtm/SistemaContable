using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;
public sealed record FilaCatalogoRequest(string Tipo,int Fila,string? Codigo,string Nombre,string? Unidad=null,string? Bodega=null,string? TipoProducto=null,bool? PermiteDecimales=null,string? PrecioVentaGTQ=null,string? PrecioVentaUSD=null);
public sealed record ImportarCatalogosRequest(Guid SolicitudId,List<FilaCatalogoRequest> Filas,string? HuellaEsperada=null);
internal sealed record RevisionCatalogos(string Estado,decimal? Tasa,string Fecha);
[ApiController][Route("api/empresas/{empresaId:guid}/inventario-importacion")]
public sealed class ImportacionInventarioController(ApplicationDbContext db,CatalogoInventarioService catalogo,TipoCambioBanguatService cambio,IDataProtectionProvider protection):ControllerBase {
 static string Normal(string? s)=> (s??"").Trim().ToUpperInvariant();
 static string Numero(decimal n)=>n.ToString("0.00",CultureInfo.InvariantCulture);
 [HttpPost("revisar")]public Task<IActionResult> Revisar(Guid empresaId,ImportarCatalogosRequest p,CancellationToken ct)=>Procesar(empresaId,p,false,ct);
 [HttpPost]public Task<IActionResult> Registrar(Guid empresaId,ImportarCatalogosRequest p,CancellationToken ct)=>Procesar(empresaId,p,true,ct);
 async Task<IActionResult> Procesar(Guid empresaId,ImportarCatalogosRequest p,bool guardar,CancellationToken ct){try{
 if(p.SolicitudId==Guid.Empty||p.Filas==null||p.Filas.Count is 0 or >1000||p.Filas.Any(f=>f==null||!CatalogoInventarioService.TipoValido(f.Tipo)||string.IsNullOrWhiteSpace(f.Nombre)||f.Fila<2))throw new ArgumentException("Carga entre 1 y 1000 filas con nombre y catálogo válidos.");
 var actorId=Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);var actor=await db.Usuarios.Where(x=>x.Id==actorId&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
 await new TiposArticuloService(db).Sembrar(empresaId,ct);
 var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{empresaId,actor,p.SolicitudId,p.Filas}))));
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int;EXEC @r=sys.sp_getapplock @Resource={"inventario-movimientos-"+empresaId},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;IF @r<0 THROW 51000,'Inventario ocupado',1;",ct);
 var previo=await db.ImportacionesCatalogo.SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.SolicitudId==p.SolicitudId,ct);if(previo!=null){if(previo.Huella!=hash||previo.Usuario!=actor)throw new InvalidOperationException("Solicitud usada con otros datos.");return Ok(new{registrado=true,registros=previo.Registros});}
 await new TiposArticuloService(db).Sembrar(empresaId,ct);var tipos=await db.TiposArticulo.AsNoTracking().Where(x=>x.EmpresaId==empresaId).OrderBy(x=>x.Id).ToListAsync(ct);
 var listas=new Dictionary<string,List<CatalogoInventarioResponse>>();foreach(var tipo in new[]{"unidades","bodegas","productos"})listas[tipo]=await catalogo.ListarAsync(empresaId,tipo,ct);
 var estado=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash+JsonSerializer.Serialize(listas)+JsonSerializer.Serialize(tipos))));var protector=protection.CreateProtector("Inventario.Importacion.Revision.v2");var hoy=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6)).ToString("yyyy-MM-dd");RevisionCatalogos? revision=null;
 if(guardar){try{revision=JsonSerializer.Deserialize<RevisionCatalogos>(protector.Unprotect(p.HuellaEsperada??""));}catch(Exception e)when(e is CryptographicException or JsonException or ArgumentException){throw new InvalidOperationException("Revisa el archivo antes de confirmar.");}if(revision==null||revision.Estado!=estado||revision.Fecha!=hoy)throw new InvalidOperationException("Los catálogos, el archivo o la fecha cambiaron. Revisa la carga nuevamente.");}
 var referencias=new Dictionary<(string,string),CatalogoInventarioResponse>();var definiciones=new Dictionary<(string,string),(string Nombre,bool? Decimales)>();var resumen=new List<object>();var nuevos=new List<Articulo>();int creados=0,reutilizados=0;
 string Siguiente(string tipo){var prefijo=tipo=="productos"?"IT-":tipo=="unidades"?"UND-":"BDG-";var max=listas[tipo].Select(x=>x.Codigo).Where(x=>x.StartsWith(prefijo,StringComparison.OrdinalIgnoreCase)).Select(x=>long.TryParse(x[prefijo.Length..],out var n)?n:0).DefaultIfEmpty().Max();if(max>=999999999999999999)throw new InvalidOperationException("Numeración agotada.");return prefijo+(max+1).ToString("D6");}
 async Task<CatalogoInventarioResponse> Referencia(string tipo,string? valor){var key=Normal(valor);if(referencias.TryGetValue((tipo,key),out var conocida))return conocida;var matches=listas[tipo].Where(x=>Normal(x.Codigo)==key).ToList();if(matches.Count==0)matches=listas[tipo].Where(x=>Normal(x.Nombre)==key).ToList();if(key.Length==0||matches.Count!=1||!matches[0].Activo)throw new ArgumentException($"{(tipo=="unidades"?"Unidad":"Bodega")} '{valor}' no encontrada, ambigua o inactiva. Usa su código o nombre exacto.");await Task.CompletedTask;return matches[0];}
 foreach(var f in p.Filas.OrderBy(x=>x.Tipo=="unidades"?0:x.Tipo=="bodegas"?1:2)){
 try{
 var alias=Normal(f.Codigo);var nombre=Normal(f.Nombre);
 if(f.Tipo!="productos"){
 var key=(f.Tipo,alias.Length>0?alias:nombre);var definicion=(nombre,f.Tipo=="unidades"?f.PermiteDecimales:null);
 if(definiciones.TryGetValue(key,out var anterior)&&anterior!=definicion)throw new ArgumentException("La misma referencia tiene nombres o reglas de decimales diferentes.");definiciones[key]=definicion;
 var candidatos=listas[f.Tipo].Where(x=>alias.Length>0&&Normal(x.Codigo)==alias).ToList();if(candidatos.Count==0)candidatos=listas[f.Tipo].Where(x=>Normal(x.Nombre)==nombre).ToList();
 CatalogoInventarioResponse row;string accion;
 if(candidatos.Count>0){if(candidatos.Count!=1||!candidatos[0].Activo||Normal(candidatos[0].Nombre)!=nombre||f.Tipo=="unidades"&&candidatos[0].PermiteDecimales!=(f.PermiteDecimales??false))throw new ArgumentException("La unidad o bodega existente está inactiva o sus datos no coinciden.");row=candidatos[0];accion="Reutilizar";reutilizados++;}
 else{var input=new CatalogoInventarioRequest{Codigo=Siguiente(f.Tipo),Nombre=f.Nombre,PermiteDecimales=f.Tipo=="unidades"?f.PermiteDecimales:null};Validar(input);row=await catalogo.GuardarAsync(empresaId,f.Tipo,null,input,ct);listas[f.Tipo].Add(row);accion="Crear";creados++;}
 foreach(var referencia in new[]{alias,nombre})if(referencia.Length>0){if(referencias.TryGetValue((f.Tipo,referencia),out var repetida)&&repetida.Id!=row.Id)throw new ArgumentException("Referencia ambigua en el archivo.");referencias[(f.Tipo,referencia)]=row;}
 resumen.Add(new{tipo=f.Tipo,fila=f.Fila,row.Codigo,row.Nombre,accion,precioVentaGTQ=(decimal?)null,precioVentaUSD=(decimal?)null});continue;
 }
 var clasificacion=await new TiposArticuloService(db).Resolver(empresaId,null,f.TipoProducto,ct);var unidad=await Referencia("unidades",f.Unidad);var bodega=clasificacion.Comportamiento=="Servicio"?null:await Referencia("bodegas",f.Bodega);
 var precio=f.PrecioVentaGTQ;if(clasificacion.Comportamiento is not("Venta" or "Servicio")){if(!string.IsNullOrWhiteSpace(precio)&&(!decimal.TryParse(precio,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var v)||v!=0))throw new ArgumentException("Los precios de venta corresponden a artículos Venta. Para producción deja el precio vacío o en cero.");precio=null;}
 var producto=new CatalogoInventarioRequest{Codigo=alias.Length==0?await new TiposArticuloService(db).Siguiente(empresaId,clasificacion,ct):alias,Nombre=f.Nombre,UnidadMedidaId=unidad.Id,BodegaPredeterminadaId=bodega?.Id,TipoProducto=f.TipoProducto,TipoArticuloId=clasificacion.Id,PrecioVentaGTQ=precio};Validar(producto);var creado=await catalogo.GuardarAsync(empresaId,"productos",null,producto,ct);listas["productos"].Add(creado);var a=await db.Articulos.SingleAsync(x=>x.Id==creado.Id,ct);nuevos.Add(a);creados++;
 }catch(Exception e)when(e is ArgumentException or InvalidOperationException){throw new ArgumentException($"{f.Tipo}, fila {f.Fila}: {e.Message}");}}
 decimal? tasa=revision?.Tasa;string fecha=revision?.Fecha??hoy;
 if(nuevos.Any(x=>(x.TipoProducto=="Venta"||x.TipoProducto=="Servicio")&&x.PrecioVentaGTQ.HasValue)){
 if(!guardar){try{var dato=JsonSerializer.SerializeToElement(await cambio.ConsultarAsync(ct));tasa=dato.GetProperty("tipoCambio").GetDecimal();fecha=dato.GetProperty("fecha").GetString()!;}catch(Exception e)when(e is HttpRequestException or TaskCanceledException or InvalidOperationException){throw new InvalidOperationException("No se pudo obtener el tipo de cambio del día. Reintenta Revisar datos; ninguna fila se guardó.");}}
 if(tasa is null or <=0||fecha!=hoy)throw new InvalidOperationException("Revisa nuevamente para obtener el tipo de cambio del día.");
 foreach(var a in nuevos.Where(x=>(x.TipoProducto=="Venta"||x.TipoProducto=="Servicio")&&x.PrecioVentaGTQ.HasValue))a.PrecioVentaUSD=decimal.Round(a.PrecioVentaGTQ!.Value/tasa.Value,2,MidpointRounding.AwayFromZero);
 }
 var filasProductos=p.Filas.Where(x=>x.Tipo=="productos").ToList();for(int i=0;i<nuevos.Count;i++){var a=nuevos[i];resumen.Add(new{tipo="productos",fila=filasProductos[i].Fila,a.Codigo,a.Nombre,accion="Crear",a.PrecioVentaGTQ,a.PrecioVentaUSD});}
 var huella=protector.Protect(JsonSerializer.Serialize(new RevisionCatalogos(estado,tasa,fecha)));
 if(!guardar){await tx.RollbackAsync(ct);db.ChangeTracker.Clear();return Ok(new{registrado=false,registros=creados,reutilizados,huella,tipoCambio=tasa,fechaTipoCambio=fecha,filas=resumen});}
 db.ImportacionesCatalogo.Add(new(){EmpresaId=empresaId,SolicitudId=p.SolicitudId,Huella=hash,Usuario=actor,Registros=creados});await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Ok(new{registrado=true,registros=creados,reutilizados});
 }catch(ArgumentException e){return Problem(statusCode:400,detail:e.Message);}catch(InvalidOperationException e){return Problem(statusCode:409,detail:e.Message);}}
 static void Validar(CatalogoInventarioRequest input){var errores=new List<ValidationResult>();if(!Validator.TryValidateObject(input,new ValidationContext(input),errores,true))throw new ArgumentException(string.Join(" ",errores.Select(x=>x.ErrorMessage)));}
}
