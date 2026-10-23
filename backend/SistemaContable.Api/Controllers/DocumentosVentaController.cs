using SistemaContable.Api.Services.Inventario;
using System.Security.Claims;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
public sealed record LineaVentaRequest(Guid ArticuloId, decimal Cantidad, decimal Precio, decimal Descuento = 0, int Iva = 12, [MaxLength(200)] string? MotivoSinIva = null);
public sealed record DocumentoVentaRequest(Guid ClienteId, DateOnly Fecha, DateOnly? VigenciaHasta,
 string Moneda, [MaxLength(1000)] string? Observaciones, List<LineaVentaRequest> Lineas, Guid? Version, Guid? BodegaId=null);
public sealed record AccionVentaRequest(Guid Version, [MaxLength(500)] string? Motivo = null, DateOnly? Fecha = null);
public sealed record LineaVentaDatos(Guid ArticuloId,string Codigo,string Nombre,string Unidad,decimal Cantidad,decimal Precio,decimal Descuento,int Iva,string? MotivoSinIva,decimal Base,decimal Impuesto,decimal Importe,bool Servicio=false);
public sealed record VentaDatos(string Empresa,string? NitEmpresa,string Cliente,string CodigoCliente,string? Identificacion,string? TipoIdentificacion,string? NumeroIdentificacion,string? DireccionFiscal,string? DireccionEntrega,string Moneda,string CondicionPago,int DiasCredito,decimal LimiteCredito,string? Observaciones,List<LineaVentaDatos> Lineas,decimal Base,decimal Impuesto,string? RegistradoPor=null,string? RegimenIva=null,Guid? BodegaId=null,string? BodegaNombre=null,bool InventarioReservado=false);
public sealed record AsignarBodegaVentaRequest(Guid Version,Guid BodegaId);
public sealed record EventoVenta(string Accion,string Usuario,DateTimeOffset Fecha,string? Motivo,Guid? UsuarioId=null);
[ApiController]
[Route("api/empresas/{empresaId:guid}/documentos-venta/{tipo}")]
public sealed class DocumentosVentaController(ApplicationDbContext db) : ControllerBase
{
 static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
 static DateOnly Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
 static bool TipoValido(string tipo)=>tipo is "Cotizacion" or "Orden";
 static T Leer<T>(string s)=>JsonSerializer.Deserialize<T>(s,Json)!;
 object Vista(DocumentoVenta d)=>new {d.Id,d.Tipo,d.Numero,d.Estado,d.Fecha,d.VigenciaHasta,d.CotizacionOrigenId,d.CotizacionOrigenNumero,d.ClienteId,d.Total,d.Version,datos=Leer<VentaDatos>(d.DatosJson),auditoria=Leer<List<EventoVenta>>(d.AuditoriaJson)};
 async Task<string> Usuario(CancellationToken ct){var id=Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);return await db.Usuarios.Where(x=>x.Id==id).Select(x=>x.NombreUsuario).SingleAsync(ct);}
 async Task<string> NombreUsuario(CancellationToken ct){var id=Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);var u=await db.Usuarios.AsNoTracking().SingleAsync(x=>x.Id==id,ct);var nombre=string.Join(" ",new[]{u.Nombre,u.Apellidos}.Where(x=>!string.IsNullOrWhiteSpace(x))).Trim();return string.IsNullOrWhiteSpace(nombre)?u.NombreUsuario:nombre+" ("+u.NombreUsuario+")";}
 void Evento(DocumentoVenta d,string accion,string usuario,string? motivo=null){var events=Leer<List<EventoVenta>>(d.AuditoriaJson);events.Add(new(accion,usuario,DateTimeOffset.UtcNow,motivo));d.AuditoriaJson=JsonSerializer.Serialize(events,Json);d.Version=Guid.NewGuid();}
 async Task Bloquear(Guid empresa,CancellationToken ct){foreach(var recurso in new[]{"documentos-venta-"+empresa,"inventario-movimientos-"+empresa})await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Ventas ocupadas', 1;",ct);}
 async Task<DocumentoVenta?> Obtener(Guid empresa,string tipo,Guid id,CancellationToken ct)=>await db.DocumentosVenta.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Tipo==tipo&&x.Id==id,ct);
 async Task<string?> Revisar(DocumentoVenta d,CancellationToken ct){
 if(d.Estado!="Borrador")return "El documento ya no está en borrador.";
 if(d.Tipo=="Cotizacion"&&d.VigenciaHasta<Hoy)return "La cotización está vencida; actualiza su vigencia.";
 if(!await db.Clientes.AnyAsync(x=>x.Id==d.ClienteId&&x.EmpresaId==d.EmpresaId&&x.Activo,ct))return "El cliente está inactivo.";
 var ids=Leer<VentaDatos>(d.DatosJson).Lineas.Select(x=>x.ArticuloId).Distinct().ToArray();
 if(await (from a in db.Articulos join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id where a.EmpresaId==d.EmpresaId&&a.Activo&&u.Activo&&(a.TipoProducto=="Venta"||a.TipoProducto=="Servicio")&&ids.Contains(a.Id) select a.Id).CountAsync(ct)!=ids.Length)return "Hay artículos o unidades inactivos o no destinados a venta; actualiza el documento.";
 return null;
 }
 [HttpGet("opciones")]
 public async Task<IActionResult> Opciones(Guid empresaId,string tipo,CancellationToken ct){if(!TipoValido(tipo))return BadRequest();var reservas=await ReservasVenta.Consultar(db,empresaId,ct);var saldos=await db.ExistenciasInventario.AsNoTracking().Where(x=>x.EmpresaId==empresaId).ToListAsync(ct);return Ok(new{bodegas=await db.Bodegas.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Activo).Select(x=>new{x.Id,x.Codigo,x.Nombre}).ToListAsync(ct),existencias=saldos.Select(x=>new{x.ArticuloId,x.BodegaId,x.Cantidad,comprometido=reservas.GetValueOrDefault((x.ArticuloId,x.BodegaId)),disponible=x.Cantidad-reservas.GetValueOrDefault((x.ArticuloId,x.BodegaId))}),fecha=Hoy,regimenIva=await db.Empresas.Where(x=>x.Id==empresaId).Select(x=>x.RegimenIva).SingleAsync(ct),clientes=await db.Clientes.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Activo).OrderBy(x=>x.Nombre).ToListAsync(ct),articulos=await (from a in db.Articulos.AsNoTracking() join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id where a.EmpresaId==empresaId&&a.Activo&&u.Activo&&(a.TipoProducto=="Venta"||a.TipoProducto=="Servicio") orderby a.Codigo select new{a.Id,a.Codigo,a.Nombre,a.PrecioVentaGTQ,a.PrecioVentaUSD,unidad=u.Codigo,u.PermiteDecimales}).ToListAsync(ct)});}
 [HttpGet]
 public async Task<IActionResult> Listar(Guid empresaId,string tipo,CancellationToken ct){if(!TipoValido(tipo))return BadRequest();var rows=await db.DocumentosVenta.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Tipo==tipo).OrderByDescending(x=>x.CreatedAtUtc).ToListAsync(ct);return Ok(rows.Select(Vista));}
 [HttpPost]
 public Task<IActionResult> Crear(Guid empresaId,string tipo,DocumentoVentaRequest p,CancellationToken ct)=>Guardar(empresaId,tipo,null,p,ct);
 [HttpPut("{id:guid}")]
 public Task<IActionResult> Editar(Guid empresaId,string tipo,Guid id,DocumentoVentaRequest p,CancellationToken ct)=>Guardar(empresaId,tipo,id,p,ct);
 async Task<IActionResult> Guardar(Guid empresaId,string tipo,Guid? id,DocumentoVentaRequest p,CancellationToken ct){
 if(!TipoValido(tipo))return BadRequest();
 if(p.Fecha==default||p.Fecha>Hoy|| (tipo=="Cotizacion"&&(p.VigenciaHasta==null||p.VigenciaHasta<p.Fecha||p.VigenciaHasta<Hoy)) || (tipo=="Orden"&&p.VigenciaHasta!=null))return Problem(statusCode:400,detail:"Revisa la fecha y vigencia del documento.");
 if(p.Moneda is not ("GTQ" or "USD")||p.Lineas==null||p.Lineas.Count==0||p.Lineas.Count>100)return Problem(statusCode:400,detail:"Selecciona moneda y entre 1 y 100 líneas.");
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Bloquear(empresaId,ct);
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresaId&&x.Activa,ct))return Problem(statusCode:409,detail:"Empresa inactiva.");
 var c=await db.Clientes.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==p.ClienteId&&x.Activo,ct);if(c==null)return Problem(statusCode:400,detail:"Selecciona un cliente activo de esta empresa.");
 var bodega=await db.Bodegas.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==p.BodegaId&&x.Activo,ct);if(bodega==null)return Problem(statusCode:400,detail:"Selecciona la bodega de salida del documento.");
 if(c.CondicionPago=="Credito"&&p.Moneda!=c.MonedaPreferida)return Problem(statusCode:400,detail:"Para crédito utiliza la moneda configurada en el cliente.");
 var row=id.HasValue?await Obtener(empresaId,tipo,id.Value,ct):new DocumentoVenta{EmpresaId=empresaId,Tipo=tipo};if(row==null)return NotFound();
 if(id.HasValue&&(row.Version!=p.Version||row.Estado!="Borrador"))return Problem(statusCode:409,detail:"El documento cambió o ya fue confirmado. Actualiza la lista.");
 var regimen=await db.Empresas.Where(x=>x.Id==empresaId).Select(x=>x.RegimenIva).SingleAsync(ct);if(regimen is not ("General" or "Pequeno"))return Problem(statusCode:409,detail:"Configura el régimen de IVA de esta empresa antes de registrar ventas.");
 var lineas=new List<LineaVentaDatos>();decimal total=0;
 foreach(var l in p.Lineas){
 if(regimen=="Pequeno"&&l.Iva!=0)return Problem(statusCode:400,detail:"Pequeño contribuyente no utiliza el desglose de IVA del 12%.");
 if(l.Cantidad<=0||l.Cantidad>999999999m||decimal.Round(l.Cantidad,4)!=l.Cantidad||l.Precio<0||l.Precio>9999999999.99m||decimal.Round(l.Precio,2)!=l.Precio||l.Descuento<0||l.Descuento>100||decimal.Round(l.Descuento,2)!=l.Descuento||l.Iva is not (0 or 12)||(l.Iva==0&&regimen!="Pequeno"&&string.IsNullOrWhiteSpace(l.MotivoSinIva)))return Problem(statusCode:400,detail:"Revisa cantidad, precio, descuento (0–100%) e IVA. Sin IVA requiere un motivo.");
 var a=await (from art in db.Articulos.AsNoTracking() join u in db.UnidadesMedida on art.UnidadMedidaId equals u.Id where art.EmpresaId==empresaId&&art.Id==l.ArticuloId&&art.Activo&&u.Activo&&(art.TipoProducto=="Venta"||art.TipoProducto=="Servicio") select new{art.Id,art.Codigo,art.Nombre,art.TipoProducto,unidad=u.Codigo,u.PermiteDecimales}).SingleOrDefaultAsync(ct);
 if(a==null)return Problem(statusCode:400,detail:"Selecciona artículos de venta activos de esta empresa.");
 if(!a.PermiteDecimales&&decimal.Truncate(l.Cantidad)!=l.Cantidad)return Problem(statusCode:400,detail:"La unidad seleccionada requiere cantidades enteras.");
 var importe=decimal.Round(l.Cantidad*l.Precio*(1-l.Descuento/100m),2,MidpointRounding.AwayFromZero);if(importe>9999999999999999.99m||total>9999999999999999.99m-importe)return Problem(statusCode:400,detail:"El total supera el límite permitido.");
 var baseLinea=decimal.Round(importe/(1+l.Iva/100m),2,MidpointRounding.AwayFromZero);
 total+=importe;lineas.Add(new(a.Id,a.Codigo,a.Nombre,a.unidad,l.Cantidad,l.Precio,l.Descuento,l.Iva,regimen=="Pequeno"?"Régimen pequeño contribuyente":l.MotivoSinIva?.Trim(),baseLinea,importe-baseLinea,importe,a.TipoProducto=="Servicio"));
 }
 var empresa=await db.Empresas.AsNoTracking().SingleAsync(x=>x.Id==empresaId,ct);
 row.ClienteId=c.Id;row.Fecha=p.Fecha;row.VigenciaHasta=p.VigenciaHasta;row.Total=total;
 row.DatosJson=JsonSerializer.Serialize(new VentaDatos(empresa.Nombre,empresa.Nit,c.Nombre,c.Codigo,c.Identificacion,c.TipoIdentificacion,c.NumeroIdentificacion,c.Direccion,c.DireccionEntrega,p.Moneda,c.CondicionPago,c.DiasCredito,c.LimiteCredito,p.Observaciones?.Trim(),lineas,lineas.Sum(x=>x.Base),lineas.Sum(x=>x.Impuesto),await NombreUsuario(ct),regimen,bodega.Id,bodega.Codigo+" · "+bodega.Nombre,tipo=="Orden"),Json);
 if(!id.HasValue){var n=await db.DocumentosVenta.CountAsync(x=>x.EmpresaId==empresaId&&x.Tipo==tipo,ct)+1;row.Numero=$"{(tipo=="Cotizacion"?"COT":"OV")}-{n:D6}";db.DocumentosVenta.Add(row);}
 if(tipo=="Orden")try{await ReservasVenta.Validar(db,empresaId,bodega.Id,lineas.Select(l=>(l.ArticuloId,l.Cantidad)),ct,row.Id);}catch(InvalidOperationException ex){return Problem(statusCode:409,detail:ex.Message);}
 row.Estado="Confirmado";Evento(row,"Registrar",await Usuario(ct));await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return id.HasValue?Ok(Vista(row)):StatusCode(201,Vista(row));
 }
 [HttpPost("{id:guid}/bodega")]
 public async Task<IActionResult> AsignarBodega(Guid empresaId,string tipo,Guid id,AsignarBodegaVentaRequest p,CancellationToken ct){
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Bloquear(empresaId,ct);
 var d=await Obtener(empresaId,tipo,id,ct);if(d==null)return NotFound();
 var datos=Leer<VentaDatos>(d.DatosJson);
 if(d.Version!=p.Version||d.Estado!="Confirmado"||datos.BodegaId!=null)return Problem(statusCode:409,detail:"Solo puedes asignar la bodega a un documento vigente que aún no tenga una asignada.");
 if(tipo=="Orden"&&(await db.EntregasVenta.AnyAsync(x=>x.OrdenId==id,ct)||await db.PreparacionesFacturaVenta.AnyAsync(x=>x.EmpresaId==empresaId&&x.OrdenNumero==d.Numero,ct)))return Problem(statusCode:409,detail:"La orden ya tiene movimientos históricos; conserva su bodega original.");
 var b=await db.Bodegas.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==p.BodegaId&&x.Activo,ct);if(b==null)return Problem(statusCode:400,detail:"Selecciona una bodega activa de esta empresa.");
 if(tipo=="Orden")try{await ReservasVenta.Validar(db,empresaId,b.Id,datos.Lineas.Select(l=>(l.ArticuloId,l.Cantidad)),ct,id);}catch(InvalidOperationException ex){return Problem(statusCode:409,detail:ex.Message);}
 d.DatosJson=JsonSerializer.Serialize(datos with {BodegaId=b.Id,BodegaNombre=b.Codigo+" · "+b.Nombre,InventarioReservado=tipo=="Orden"},Json);Evento(d,"Asignar bodega",await Usuario(ct));await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Ok(Vista(d));
 }
 [HttpPost("{id:guid}/revisar")]
 public async Task<IActionResult> RevisarConfirmacion(Guid empresaId,string tipo,Guid id,AccionVentaRequest p,CancellationToken ct){var d=await Obtener(empresaId,tipo,id,ct);if(d==null)return NotFound();if(d.Version!=p.Version)return Problem(statusCode:409,detail:"El documento cambió.");var error=await Revisar(d,ct);return error==null?Ok(Vista(d)):Problem(statusCode:409,detail:error);}
 [HttpPost("{id:guid}/confirmar")]
 public async Task<IActionResult> Confirmar(Guid empresaId,string tipo,Guid id,AccionVentaRequest p,CancellationToken ct)=>await Cambiar(empresaId,tipo,id,p,"Confirmar",ct);
 [HttpPost("{id:guid}/anular")]
 public async Task<IActionResult> Anular(Guid empresaId,string tipo,Guid id,AccionVentaRequest p,CancellationToken ct)=>await Cambiar(empresaId,tipo,id,p,"Anular",ct);
 async Task<IActionResult> Cambiar(Guid empresaId,string tipo,Guid id,AccionVentaRequest p,string accion,CancellationToken ct){
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Bloquear(empresaId,ct);
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresaId&&x.Activa,ct))return Problem(statusCode:409,detail:"Empresa inactiva.");
 var d=await Obtener(empresaId,tipo,id,ct);if(d==null)return NotFound();if(d.Version!=p.Version)return Problem(statusCode:409,detail:"El documento cambió. Actualiza la lista.");
 if(accion=="Confirmar"){var error=await Revisar(d,ct);if(error!=null)return Problem(statusCode:409,detail:error);d.Estado="Confirmado";}
 else {if(d.Tipo=="Orden"&&await db.PreparacionesFacturaVenta.AnyAsync(f=>f.EmpresaId==empresaId&&f.OrdenNumero==d.Numero&&f.Estado!="Anulada",ct))return Problem(statusCode:409,detail:"La orden tiene una factura vigente.");if(d.Tipo=="Orden"&&await db.EntregasVenta.AnyAsync(x=>x.EmpresaId==empresaId&&x.OrdenId==d.Id,ct))return Problem(statusCode:409,detail:"La orden tiene entregas registradas y no puede anularse.");if(d.Estado is "Anulado" or "Convertido")return Problem(statusCode:409,detail:"El estado actual no permite anular.");if(string.IsNullOrWhiteSpace(p.Motivo))return Problem(statusCode:400,detail:"Indica el motivo de anulación.");d.Estado="Anulado";}
 Evento(d,accion,await Usuario(ct),p.Motivo?.Trim());await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Ok(Vista(d));
 }
 [HttpPost("{id:guid}/convertir")]
 public async Task<IActionResult> Convertir(Guid empresaId,string tipo,Guid id,AccionVentaRequest p,CancellationToken ct){
 if(tipo!="Cotizacion"||p.Fecha==null||p.Fecha==default||p.Fecha>Hoy)return Problem(statusCode:400,detail:"Selecciona la fecha de la orden.");
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Bloquear(empresaId,ct);
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresaId&&x.Activa,ct))return Problem(statusCode:409,detail:"Empresa inactiva.");
 var q=await Obtener(empresaId,tipo,id,ct);if(q==null)return NotFound();
 var previo=await db.DocumentosVenta.SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.CotizacionOrigenId==id,ct);if(previo!=null)return Ok(Vista(previo));
 if(q.Version!=p.Version||q.Estado!="Confirmado")return Problem(statusCode:409,detail:"Confirma la cotización vigente antes de convertirla.");
 if(q.VigenciaHasta<Hoy||p.Fecha<q.Fecha)return Problem(statusCode:409,detail:"La cotización está vencida o la fecha de orden es anterior.");
 var temporal=new DocumentoVenta{EmpresaId=empresaId,ClienteId=q.ClienteId,DatosJson=q.DatosJson};var error=await Revisar(temporal,ct);if(error!=null)return Problem(statusCode:409,detail:error);
 var n=await db.DocumentosVenta.CountAsync(x=>x.EmpresaId==empresaId&&x.Tipo=="Orden",ct)+1;
 var datosCotizacion=Leer<VentaDatos>(q.DatosJson);if(datosCotizacion.BodegaId==null)return Problem(statusCode:409,detail:"Asigna la bodega a la cotización antes de generar la orden.");try{await ReservasVenta.Validar(db,empresaId,datosCotizacion.BodegaId.Value,datosCotizacion.Lineas.Select(l=>(l.ArticuloId,l.Cantidad)),ct);}catch(InvalidOperationException ex){return Problem(statusCode:409,detail:ex.Message);}
 var orden=new DocumentoVenta{EmpresaId=empresaId,ClienteId=q.ClienteId,Tipo="Orden",Estado="Confirmado",Numero=$"OV-{n:D6}",Fecha=p.Fecha.Value,CotizacionOrigenId=q.Id,CotizacionOrigenNumero=q.Numero,Total=q.Total,DatosJson=JsonSerializer.Serialize(Leer<VentaDatos>(q.DatosJson) with {RegistradoPor=await NombreUsuario(ct),InventarioReservado=true},Json)};
 var usuario=await Usuario(ct);Evento(orden,"Registrar desde cotización",usuario);q.Estado="Convertido";Evento(q,"Convertir a "+orden.Numero,usuario);db.DocumentosVenta.Add(orden);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return StatusCode(201,Vista(orden));
 }
}
