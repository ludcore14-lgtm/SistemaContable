using System.Security.Claims;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;
public sealed record LineaEntregaRequest(int LineaOrden,decimal Cantidad);
public sealed record EntregaVentaRequest(Guid OrdenId,Guid BodegaId,Guid VersionOrden,Guid SolicitudId,List<LineaEntregaRequest> Lineas,[MaxLength(500)]string? Observaciones);
[ApiController]
[Route("api/empresas/{empresaId:guid}/entregas-venta")]
public sealed class EntregasVentaController(ApplicationDbContext db,MovimientosInventarioService inventario):ControllerBase {
 static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
 static DateOnly Hoy=>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
 static VentaDatos Datos(string json)=>JsonSerializer.Deserialize<VentaDatos>(json,Json)!;
 async Task Bloquear(Guid empresa,string prefijo,CancellationToken ct){var recurso=prefijo+empresa;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int;EXEC @r=sys.sp_getapplock @Resource={recurso},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;IF @r<0 THROW 51000,'Registro ocupado',1;",ct);}
 async Task<Dictionary<int,decimal>> Entregadas(Guid empresa,Guid orden,CancellationToken ct)=>await (from l in db.LineasEntregaVenta.AsNoTracking() join e in db.EntregasVenta on l.EntregaId equals e.Id where e.EmpresaId==empresa&&e.OrdenId==orden group l by l.LineaOrden into g select new{Linea=g.Key,Cantidad=g.Sum(x=>x.Cantidad)}).ToDictionaryAsync(x=>x.Linea,x=>x.Cantidad,ct);
 [HttpGet("opciones")]
 public async Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct){
 var ordenes=await db.DocumentosVenta.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Tipo=="Orden"&&x.Estado=="Confirmado").OrderByDescending(x=>x.CreatedAtUtc).ToListAsync(ct);
 var result=new List<object>();foreach(var o in ordenes){var d=Datos(o.DatosJson);if(d.Lineas.Any(x=>x.Servicio))return Problem(statusCode:409,detail:"La orden incluye servicios. Factúrala desde Órdenes de venta; no registra entrega física de servicios.");var entregadas=await Entregadas(empresaId,o.Id,ct);if(d.Lineas.Where((l,i)=>l.Cantidad>entregadas.GetValueOrDefault(i)).Any())result.Add(new{o.Id,o.Numero,o.Fecha,o.Version,cliente=d.Cliente,codigoCliente=d.CodigoCliente});}
 return Ok(new{fecha=Hoy,ordenes=result,bodegas=await db.Bodegas.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Activo).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre}).ToListAsync(ct)});
 }
 [HttpGet("orden/{ordenId:guid}")]
 public async Task<IActionResult> Consultar(Guid empresaId,Guid ordenId,Guid bodegaId,CancellationToken ct){
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Bloquear(empresaId,"documentos-venta-",ct);await Bloquear(empresaId,"inventario-movimientos-",ct);
 var o=await db.DocumentosVenta.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==ordenId&&x.Tipo=="Orden"&&x.Estado=="Confirmado",ct);if(o==null)return NotFound();
 var b=await db.Bodegas.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==bodegaId&&x.Activo,ct);if(b==null)return Problem(statusCode:400,detail:"Selecciona una bodega activa de esta empresa.");
 var d=Datos(o.DatosJson);if(d.Lineas.Any(x=>x.Servicio))return Problem(statusCode:409,detail:"La orden incluye servicios. Factúrala desde Órdenes de venta; no registra entrega física de servicios.");var entregadas=await Entregadas(empresaId,o.Id,ct);var ids=d.Lineas.Select(x=>x.ArticuloId).Distinct().ToArray();
 var saldos=await db.ExistenciasInventario.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.BodegaId==bodegaId&&ids.Contains(x.ArticuloId)).ToDictionaryAsync(x=>x.ArticuloId,x=>x.Cantidad,ct);
 var activos=await (from a in db.Articulos join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id where a.EmpresaId==empresaId&&a.Activo&&a.TipoProducto=="Venta"&&u.Activo&&ids.Contains(a.Id) select new{a.Id,u.PermiteDecimales}).ToDictionaryAsync(x=>x.Id,x=>x.PermiteDecimales,ct);
 var result=new{o.Id,o.Numero,o.Version,datos=d,bodega=b.Nombre,lineas=d.Lineas.Select((l,i)=>new{lineaOrden=i,l.ArticuloId,l.Codigo,l.Nombre,l.Unidad,cantidad=l.Cantidad,entregada=entregadas.GetValueOrDefault(i),pendiente=l.Cantidad-entregadas.GetValueOrDefault(i),existencia=saldos.GetValueOrDefault(l.ArticuloId),activo=activos.ContainsKey(l.ArticuloId),permiteDecimales=activos.GetValueOrDefault(l.ArticuloId)})};
 await tx.CommitAsync(ct);return Ok(result);
 }
 async Task<object> Vista(EntregaVenta e,CancellationToken ct){var lineas=await db.LineasEntregaVenta.AsNoTracking().Where(x=>x.EntregaId==e.Id).OrderBy(x=>x.LineaOrden).ToListAsync(ct);var d=Datos(e.DatosJson);return new{e.Id,e.Numero,e.OrdenId,e.OrdenNumero,e.BodegaId,e.BodegaNombre,e.Fecha,e.Usuario,e.Observaciones,e.CreatedAtUtc,datos=d,lineas=lineas.Select(l=>new{l.LineaOrden,l.Cantidad,l.MovimientoId,articulo=d.Lineas[l.LineaOrden].Nombre,codigo=d.Lineas[l.LineaOrden].Codigo,unidad=d.Lineas[l.LineaOrden].Unidad})};}
 [HttpGet]
 public async Task<IActionResult> Historial(Guid empresaId,CancellationToken ct){var rows=await db.EntregasVenta.AsNoTracking().Where(x=>x.EmpresaId==empresaId).OrderByDescending(x=>x.CreatedAtUtc).ToListAsync(ct);var result=new List<object>();foreach(var e in rows)result.Add(await Vista(e,ct));return Ok(result);}
 [HttpPost]
 public async Task<IActionResult> Registrar(Guid empresaId,EntregaVentaRequest p,CancellationToken ct){
 if(p.SolicitudId==Guid.Empty||p.Lineas==null||p.Lineas.Count is 0 or >100||p.Lineas.Any(x=>x.LineaOrden<0||x.Cantidad<=0||x.Cantidad>999999999m||decimal.Round(x.Cantidad,4)!=x.Cantidad)||p.Lineas.Select(x=>x.LineaOrden).Distinct().Count()!=p.Lineas.Count)return Problem(statusCode:400,detail:"Indica entre 1 y 100 líneas distintas con cantidades positivas y hasta cuatro decimales.");
 var uid=Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
 var payload=JsonSerializer.Serialize(new{p.OrdenId,p.BodegaId,p.VersionOrden,lineas=p.Lineas.OrderBy(x=>x.LineaOrden),observaciones=p.Observaciones?.Trim()},Json);
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Bloquear(empresaId,"documentos-venta-",ct);await Bloquear(empresaId,"inventario-movimientos-",ct);
 var previo=await db.EntregasVenta.SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.SolicitudId==p.SolicitudId,ct);if(previo!=null){if(previo.SolicitudJson!=payload||previo.UsuarioId!=uid)return Problem(statusCode:409,detail:"Esta solicitud ya se utilizó con otros datos.");var vista=await Vista(previo,ct);await tx.CommitAsync(ct);return Ok(vista);}
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresaId&&x.Activa,ct))return Problem(statusCode:409,detail:"Empresa inactiva.");
 var o=await db.DocumentosVenta.SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==p.OrdenId&&x.Tipo=="Orden",ct);if(o==null)return NotFound();if(o.Estado!="Confirmado"||o.Version!=p.VersionOrden)return Problem(statusCode:409,detail:"La orden cambió o no está registrada. Consulta nuevamente.");
 if(!await db.Clientes.AnyAsync(x=>x.Id==o.ClienteId&&x.EmpresaId==empresaId&&x.Activo,ct))return Problem(statusCode:409,detail:"El cliente está inactivo.");
 var b=await db.Bodegas.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==p.BodegaId&&x.Activo,ct);if(b==null)return Problem(statusCode:400,detail:"Selecciona una bodega activa de esta empresa.");
 var d=Datos(o.DatosJson);if(d.Lineas.Any(x=>x.Servicio))return Problem(statusCode:409,detail:"La orden incluye servicios. Factúrala desde Órdenes de venta; no registra entrega física de servicios.");var entregadas=await Entregadas(empresaId,o.Id,ct);
 var pendientes=d.Lineas.Select((l,i)=>new LineaEntregaRequest(i,l.Cantidad-entregadas.GetValueOrDefault(i))).Where(x=>x.Cantidad>0).ToArray();
 if(p.Lineas.Count!=pendientes.Length||pendientes.Any(x=>!p.Lineas.Any(l=>l.LineaOrden==x.LineaOrden&&l.Cantidad==x.Cantidad)))return Problem(statusCode:409,detail:"La entrega debe incluir las cantidades pendientes completas de la orden. No se pueden modificar. Consulta nuevamente.");
 foreach(var l in p.Lineas){if(l.LineaOrden>=d.Lineas.Count||l.Cantidad>d.Lineas[l.LineaOrden].Cantidad-entregadas.GetValueOrDefault(l.LineaOrden))return Problem(statusCode:409,detail:"La cantidad supera el pendiente de la orden. Consulta nuevamente.");var id=d.Lineas[l.LineaOrden].ArticuloId;if(!await db.Articulos.AnyAsync(x=>x.Id==id&&x.EmpresaId==empresaId&&x.Activo&&x.TipoProducto=="Venta",ct))return Problem(statusCode:409,detail:"Hay artículos inactivos o no destinados a venta.");}
 var actor=await db.Usuarios.SingleAsync(x=>x.Id==uid&&x.Activo,ct);
 var nombre=string.Join(" ",new[]{actor.Nombre,actor.Apellidos}.Where(x=>!string.IsNullOrWhiteSpace(x))).Trim();var registradoPor=string.IsNullOrWhiteSpace(nombre)?actor.NombreUsuario:nombre+" ("+actor.NombreUsuario+")";
 var n=await db.EntregasVenta.CountAsync(x=>x.EmpresaId==empresaId,ct)+1;
 var e=new EntregaVenta{EmpresaId=empresaId,OrdenId=o.Id,OrdenNumero=o.Numero,BodegaId=b.Id,BodegaNombre=b.Codigo+" · "+b.Nombre,SolicitudId=p.SolicitudId,SolicitudJson=payload,Numero=$"ENT-{n:D6}",DatosJson=JsonSerializer.Serialize(d with {RegistradoPor=registradoPor},Json),Fecha=Hoy,UsuarioId=uid,Usuario=actor.NombreUsuario,Observaciones=p.Observaciones?.Trim()};
 db.EntregasVenta.Add(e);
 foreach(var l in p.Lineas.OrderBy(x=>x.LineaOrden)){var m=await inventario.RegistrarEnTransaccionAsync(empresaId,uid,new MovimientoInventarioRequest{SolicitudId=Guid.NewGuid(),Tipo="Salida",ArticuloId=d.Lineas[l.LineaOrden].ArticuloId,BodegaOrigenId=b.Id,Cantidad=l.Cantidad,Motivo="Entrega de venta "+e.Numero,Referencia=e.Numero+" / "+o.Numero},ct,o.Id);db.LineasEntregaVenta.Add(new(){EntregaId=e.Id,LineaOrden=l.LineaOrden,Cantidad=l.Cantidad,MovimientoId=m.Id});}
 var eventos=JsonSerializer.Deserialize<List<EventoVenta>>(o.AuditoriaJson,Json)!;eventos.Add(new("Entregar "+e.Numero,actor.NombreUsuario,DateTimeOffset.UtcNow,null));o.AuditoriaJson=JsonSerializer.Serialize(eventos,Json);o.Version=Guid.NewGuid();
 await db.SaveChangesAsync(ct);var result=await Vista(e,ct);await tx.CommitAsync(ct);return StatusCode(201,result);
 }
}
