using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Services.Compras;
namespace SistemaContable.Api.Controllers;
[ApiController][Route("api/empresas/{empresaId:guid}/inicio")]
public sealed class InicioController(ApplicationDbContext db):ControllerBase{
 internal async Task<bool> Puede(Guid empresa,string codigo,CancellationToken ct){if(!await new SistemaContable.Api.Services.Seguridad.LicenciasService(db,db.LicenciaConfig ?? new ConfigurationBuilder().Build()).Permite(empresa,codigo,ct))return false;var id=Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);if(await db.Usuarios.AnyAsync(x=>x.Id==id&&x.EsSuperUsuario&&x.Activo,ct))return true;return await (from m in db.UsuarioEmpresas join ur in db.UsuarioEmpresaRoles on m.Id equals ur.UsuarioEmpresaId join r in db.Roles on ur.RolId equals r.Id join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where m.EmpresaId==empresa&&m.UsuarioId==id&&m.Activo&&r.EmpresaId==empresa&&r.Activo&&p.Activo&&p.Codigo==codigo select p.Id).AnyAsync(ct);}
 public sealed record Pendiente(string Id,string Tipo,DateOnly Fecha,string Titulo,string Moneda,decimal Importe);
 [HttpGet]public async Task<IActionResult> Resumen(Guid empresaId,CancellationToken ct){
 var hoy=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));var mes=new DateOnly(hoy.Year,hoy.Month,1);var inicio=mes.AddMonths(-11);
 var cobros=new List<Pendiente>();var pagos=new List<Pendiente>();decimal? ventasHoy=null,ventasMes=null,comprasMes=null;var serie=new List<object>();
 var ventasPermiso=await Puede(empresaId,"ventas.ordenes.ver",ct);var comprasPermiso=await Puede(empresaId,"compras.facturas.ver",ct);
 var ventas=ventasPermiso?await (from c in db.CuentasCobrarVenta.AsNoTracking() join f in db.PreparacionesFacturaVenta on c.FacturaId equals f.Id where c.EmpresaId==empresaId&&f.Estado!="Anulada"&&c.Fecha>=inicio select new{c.Fecha,Importe=c.TotalGtq}).ToListAsync(ct):null;
 var compras=comprasPermiso?await db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.FechaContable>=inicio&&!db.AsientosContables.Any(a=>a.Id==x.AsientoId&&a.Anulado)).Select(x=>new{Fecha=x.FechaContable,Importe=x.TotalGtq}).ToListAsync(ct):null;
 if(ventas!=null){ventasHoy=ventas.Where(x=>x.Fecha==hoy).Sum(x=>x.Importe);ventasMes=ventas.Where(x=>x.Fecha>=mes&&x.Fecha<mes.AddMonths(1)).Sum(x=>x.Importe);}if(compras!=null)comprasMes=compras.Where(x=>x.Fecha>=mes&&x.Fecha<mes.AddMonths(1)).Sum(x=>x.Importe);
 for(int i=0;i<12;i++){var d=inicio.AddMonths(i);serie.Add(new{mes=d.ToString("yyyy-MM"),ventas=ventas?.Where(x=>x.Fecha>=d&&x.Fecha<d.AddMonths(1)).Sum(x=>x.Importe),compras=compras?.Where(x=>x.Fecha>=d&&x.Fecha<d.AddMonths(1)).Sum(x=>x.Importe)});}
 if(await Puede(empresaId,"ventas.cobros.ver",ct)){var cuentas=await (from c in db.CuentasCobrarVenta.AsNoTracking() join f in db.PreparacionesFacturaVenta on c.FacturaId equals f.Id where c.EmpresaId==empresaId&&f.Estado!="Anulada" select new{c.Id,c.Vencimiento,c.Moneda,c.Total,f.Numero,f.DatosJson,pagado=db.CobrosVenta.Where(p=>p.CuentaCobrarId==c.Id&&!p.Anulado).Sum(p=>(decimal?)p.Importe)??0}).ToListAsync(ct);foreach(var c in cuentas){using var d=JsonDocument.Parse(c.DatosJson);if(d.RootElement.TryGetProperty("condicionPago",out var condicion)&&condicion.GetString()=="Credito"&&c.Total>c.pagado){var cliente=d.RootElement.TryGetProperty("cliente",out var nom)?nom.GetString():"Cliente";cobros.Add(new(c.Id.ToString(),"Cobro",c.Vencimiento,c.Numero+" · "+cliente,c.Moneda,c.Total-c.pagado));}}}
 if(await Puede(empresaId,"compras.pagos.ver",ct)){var saldos=await (from s in SaldosCompra.Consultar(db,empresaId) join f in db.FacturasCompra on s.Id equals f.Id where s.Pendiente>0 select new{s.Id,s.Vencimiento,s.Moneda,s.Pendiente,s.Referencia,f.ProveedorNombre}).ToListAsync(ct);pagos=saldos.Select(s=>new Pendiente(s.Id.ToString(),"Pago",s.Vencimiento,s.Referencia+" · "+s.ProveedorNombre,s.Moneda,s.Pendiente)).ToList();}
 return Ok(new{hoy,ventasHoy,ventasMes,comprasMes,serie,cobros,pagos,agendaVisible=await Puede(empresaId,"agenda.ver",ct)});
 }
 [HttpGet("graficas")]public async Task<IActionResult> Graficas(Guid empresaId,CancellationToken ct,string periodo="Mes",DateOnly? fecha=null){
 var d=fecha??DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));if(d.Year<1900||d.Year>9998||periodo is not("Día" or "Semana" or "Mes" or "Año"))return BadRequest("Selecciona un período válido.");
 var desde=periodo switch{"Día"=>d,"Semana"=>d.AddDays(-((int)d.DayOfWeek+6)%7),"Mes"=>new DateOnly(d.Year,d.Month,1),_=>new DateOnly(d.Year,1,1)};
 var hasta=periodo switch{"Día"=>desde.AddDays(1),"Semana"=>desde.AddDays(7),"Mes"=>desde.AddMonths(1),_=>desde.AddYears(1)};
 var vp=await Puede(empresaId,"ventas.ordenes.ver",ct);var cp=await Puede(empresaId,"compras.facturas.ver",ct);
 var ventas=vp?await(from c in db.CuentasCobrarVenta.AsNoTracking() join f in db.PreparacionesFacturaVenta on c.FacturaId equals f.Id where c.EmpresaId==empresaId&&f.Estado!="Anulada"&&c.Fecha>=desde&&c.Fecha<hasta select new{c.Fecha,Importe=c.TotalGtq}).ToListAsync(ct):null;
 var compras=cp?await db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.FechaContable>=desde&&x.FechaContable<hasta&&!db.AsientosContables.Any(a=>a.Id==x.AsientoId&&a.Anulado)).Select(x=>new{Fecha=x.FechaContable,Importe=x.TotalGtq}).ToListAsync(ct):null;
 var serie=new List<object>();for(var inicio=desde;inicio<hasta;inicio=periodo=="Año"?inicio.AddMonths(1):inicio.AddDays(1)){var fin=periodo=="Año"?inicio.AddMonths(1):inicio.AddDays(1);serie.Add(new{mes=inicio.ToString(periodo=="Año"?"yyyy-MM":"yyyy-MM-dd"),ventas=ventas?.Where(x=>x.Fecha>=inicio&&x.Fecha<fin).Sum(x=>x.Importe),compras=compras?.Where(x=>x.Fecha>=inicio&&x.Fecha<fin).Sum(x=>x.Importe)});}
 return Ok(new{desde,hasta=hasta.AddDays(-1),serie});
 }
}
