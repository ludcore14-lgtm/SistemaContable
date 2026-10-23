using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
namespace SistemaContable.Api.Services.Compras;
public sealed class EstadoProveedorService(ApplicationDbContext db)
{
 public async Task<object> Opciones(Guid empresa, CancellationToken ct) => new { fecha=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6)), proveedores=await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Identificacion,x.MonedaPreferida}).ToListAsync(ct) };
 public async Task<object> Consultar(Guid empresa,Guid proveedorId,DateOnly desde,DateOnly hasta,string moneda,CancellationToken ct)
 {
  if(proveedorId==Guid.Empty||desde==default||hasta<desde||hasta>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6))||moneda is not ("GTQ" or "USD")) throw new ArgumentException("Selecciona proveedor, moneda y fechas válidas no futuras.");
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
  var proveedor=await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Id==proveedorId).Select(x=>new{x.Codigo,x.Nombre}).SingleOrDefaultAsync(ct)??throw new ArgumentException("Proveedor no encontrado en esta empresa.");
  var fq=db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.ProveedorId==proveedorId&&x.Moneda==moneda&&x.FechaContable<=hasta&&!db.AsientosContables.Any(a=>a.Id==x.AsientoId&&a.Anulado));
  if(await fq.CountAsync(ct)>10000)throw new InvalidOperationException("El proveedor supera el límite de 10000 facturas del reporte.");
  var fs=await fq.ToListAsync(ct);
  var pagos=await (from p in db.PagosProveedor.AsNoTracking() join f in fq on p.FacturaId equals f.Id where p.EmpresaId==empresa&&p.Fecha<=hasta select p).ToListAsync(ct);
  var rs=await (from rv in db.ReversionesPagoProveedor.AsNoTracking() join p in db.PagosProveedor on rv.PagoId equals p.Id join f in fq on p.FacturaId equals f.Id where rv.EmpresaId==empresa&&rv.Fecha<=hasta select rv).ToListAsync(ct);
  var notas=await (from n in db.NotasCreditoCompra.AsNoTracking() join f in fq on n.FacturaId equals f.Id where n.Fecha<=hasta select n).ToListAsync(ct);
  var movimientos=new List<Movimiento>();
  foreach(var f in fs) movimientos.Add(new(f.Id,f.FechaContable,f.CreatedAtUtc,"Factura",f.Referencia,f.Referencia,f.Total,0,f.AsientoId));
  var mapa=fs.ToDictionary(x=>x.Id);
  foreach(var p in pagos) movimientos.Add(new(p.Id,p.Fecha,p.CreatedAtUtc,"Pago",p.Referencia,mapa[p.FacturaId].Referencia,0,p.Importe,p.AsientoId));
  foreach(var n in notas)movimientos.Add(new(n.Id,n.Fecha,n.CreatedAtUtc,"Nota de crédito",n.Serie+"-"+n.Numero,mapa[n.FacturaId].Referencia,0,n.Total,n.AsientoId));
  var mp=pagos.ToDictionary(x=>x.Id);
  foreach(var rv in rs){var p=mp[rv.PagoId];movimientos.Add(new(rv.Id,rv.Fecha,rv.CreatedAtUtc,"Reversión",p.Referencia,mapa[p.FacturaId].Referencia,p.Importe,0,rv.AsientoId));}
  var anticipos = await db.AnticiposProveedor.AsNoTracking().Where(a => a.EmpresaId == empresa && a.ProveedorId == proveedorId && a.Moneda == moneda && a.Fecha <= hasta).ToListAsync(ct);
  var idsAnticipos = anticipos.Select(a => a.Id).ToArray();
  var apps = await db.AplicacionesAnticipoProveedor.AsNoTracking().Where(a => a.EmpresaId == empresa && idsAnticipos.Contains(a.AnticipoId) && a.Fecha <= hasta).ToListAsync(ct);
  var idsApps = apps.Select(a => a.Id).ToArray();
  var revers = await db.ReversionesAnticipoProveedor.AsNoTracking().Where(r => r.EmpresaId == empresa && r.Fecha <= hasta && ((r.AnticipoId != null && idsAnticipos.Contains(r.AnticipoId.Value)) || (r.AplicacionId != null && idsApps.Contains(r.AplicacionId.Value)))).ToListAsync(ct);
  var anticipoMapa = anticipos.ToDictionary(a => a.Id);
  var appsMapa = apps.ToDictionary(a => a.Id);
  foreach (var a in apps) movimientos.Add(new(a.Id,a.Fecha,a.CreatedAtUtc,"Aplicación anticipo",anticipoMapa[a.AnticipoId].Referencia,mapa[a.FacturaId].Referencia,0,a.Importe,a.AsientoId));
  foreach (var r in revers.Where(r => r.AplicacionId != null)) { var a=appsMapa[r.AplicacionId!.Value]; movimientos.Add(new(r.Id,r.Fecha,r.CreatedAtUtc,"Reversión aplicación anticipo",anticipoMapa[a.AnticipoId].Referencia,mapa[a.FacturaId].Referencia,a.Importe,0,r.AsientoId)); }
  var revertidas = revers.Where(r => r.AplicacionId != null).Select(r => r.AplicacionId!.Value).ToHashSet();
  var anticiposCorte = anticipos.Select(a => new { a.Referencia, a.Fecha, disponible = revers.Any(r => r.AnticipoId == a.Id) ? 0 : a.Importe-apps.Where(x => x.AnticipoId == a.Id && !revertidas.Contains(x.Id)).Sum(x => x.Importe) }).ToList();
  var idsAsientos=movimientos.Select(x=>x.AsientoId).ToList();
  var asientos=await db.AsientosContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&idsAsientos.Contains(x.Id)).Select(x=>new{x.Id,x.Numero}).ToDictionaryAsync(x=>x.Id,x=>x.Numero,ct);
  var apertura=movimientos.Where(x=>x.Fecha<desde).Sum(x=>x.Cargo-x.Abono);var saldo=apertura;
  var detalle=movimientos.Where(x=>x.Fecha>=desde).OrderBy(x=>x.Fecha).ThenBy(x=>x.Creado).ThenBy(x=>x.Id).Select(x=>{saldo+=x.Cargo-x.Abono;return new{x.Id,x.Fecha,x.Tipo,x.Referencia,x.Factura,cargo=x.Cargo.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),abono=x.Abono.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),saldo=saldo.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),asientoNumero=asientos[x.AsientoId]};}).ToList();
  var pendientes = await SaldosCompra.Consultar(db, empresa, hasta).Where(f => f.ProveedorId == proveedorId && f.Moneda == moneda && f.Pendiente != 0).OrderBy(f => f.Vencimiento).Select(f => new { f.Referencia, f.Vencimiento, saldo = f.Pendiente }).ToListAsync(ct);
  string N(decimal n)=>n.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
  await tx.CommitAsync(ct);
  return new{proveedor,desde,hasta,moneda,anticiposDisponibles=N(anticiposCorte.Sum(a=>a.disponible)),anticipos=anticiposCorte.Select(a=>new{a.Referencia,a.Fecha,disponible=N(a.disponible)}),saldoInicial=N(apertura),saldoFinal=N(saldo),vencido=N(pendientes.Where(x=>x.Vencimiento<hasta&&x.saldo>0).Sum(x=>x.saldo)),items=detalle,pendientes=pendientes.Select(x=>new{x.Referencia,x.Vencimiento,saldo=N(x.saldo),diasVencidos=x.saldo>0?Math.Max(0,hasta.DayNumber-x.Vencimiento.DayNumber):0})};
 }
 private sealed record Movimiento(Guid Id,DateOnly Fecha,DateTimeOffset Creado,string Tipo,string Referencia,string Factura,decimal Cargo,decimal Abono,Guid AsientoId);
}

