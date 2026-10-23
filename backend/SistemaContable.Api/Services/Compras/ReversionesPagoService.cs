using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Compras;
public sealed class ReversionPagoRequest {
 public Guid SolicitudId {get;set;}
 public Guid PagoId {get;set;}
 public DateOnly Fecha {get;set;}
 public string Motivo {get;set;}="";
 public string? HuellaEsperada {get;set;}
}
public sealed class ReversionesPagoService(ApplicationDbContext db){
 static string Hash(object o)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o))));
 public async Task<object> Procesar(Guid empresa,Guid usuario,ReversionPagoRequest p,bool confirmar,CancellationToken ct){
 p.Motivo=(p.Motivo??"").Trim();
 if(p.SolicitudId==Guid.Empty||p.PagoId==Guid.Empty||p.Motivo.Length is 0 or >300||p.Fecha==default||p.Fecha>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6)))throw new ArgumentException("Indica pago, motivo hasta 300 caracteres y fecha no futura.");
 var hash=Hash(new{empresa,usuario,p.SolicitudId,p.PagoId,p.Fecha,p.Motivo});
 await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
 var recurso="inventario-movimientos-"+empresa;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Contabilidad ocupada', 1;",ct);
 var previa=await db.ReversionesPagoProveedor.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.SolicitudId==p.SolicitudId,ct);
 if(previa!=null){if(previa.HuellaSolicitud!=hash)throw new InvalidOperationException("La solicitud ya se utilizó con otros datos.");await tx.CommitAsync(ct);return new{registrado=true,reversion=previa};}
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new InvalidOperationException("Empresa inactiva.");
 var pago=await db.PagosProveedor.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==p.PagoId,ct)??throw new ArgumentException("Pago no encontrado en esta empresa.");
 if(await db.ReversionesPagoProveedor.AnyAsync(x=>x.PagoId==pago.Id,ct))throw new InvalidOperationException("El pago ya está revertido.");
 var f=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.Id==pago.FacturaId&&x.EmpresaId==empresa,ct);
 if(p.Fecha<pago.Fecha||await db.PagosProveedor.AnyAsync(x=>x.FacturaId==f.Id&&x.Fecha>p.Fecha,ct)||await (from rv in db.ReversionesPagoProveedor join pg in db.PagosProveedor on rv.PagoId equals pg.Id where pg.FacturaId==f.Id&&rv.Fecha>p.Fecha select rv.Id).AnyAsync(ct))throw new ArgumentException("La fecha debe ser igual o posterior al pago y a las operaciones anteriores de esta factura.");
 var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=p.Fecha&&x.FechaFin>=p.Fecha).ToListAsync(ct);
 if(periodos.Count!=1)throw new InvalidOperationException("Debe existir un único período abierto para la reversión.");
 var original=await db.AsientosContables.AsNoTracking().SingleAsync(x=>x.Id==pago.AsientoId&&x.EmpresaId==empresa,ct);
 if(original.Anulado)throw new InvalidOperationException("El asiento original no está vigente.");
 var lineas=await db.DetallesAsiento.AsNoTracking().Where(x=>x.AsientoContableId==original.Id).OrderBy(x=>x.Linea).ToListAsync(ct);
 if(lineas.Count<2||lineas.Sum(x=>x.Debe)!=lineas.Sum(x=>x.Haber)||lineas.Sum(x=>x.Debe)<=0)throw new InvalidOperationException("Revisa el asiento original del pago.");
 var ids=lineas.Select(x=>x.CuentaContableId).Distinct().ToArray();
 if(await db.CuentasContables.CountAsync(x=>x.EmpresaId==empresa&&x.Activa&&ids.Contains(x.Id),ct)!=ids.Length||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId!=null&&ids.Contains(x.CuentaPadreId.Value),ct))throw new InvalidOperationException("Las cuentas originales deben estar activas y ser de movimiento.");
 var activos=await db.PagosProveedor.AsNoTracking().Where(x=>x.FacturaId==f.Id&&!db.ReversionesPagoProveedor.Any(rv=>rv.PagoId==x.Id)).ToListAsync(ct);
 if(await db.NotasCreditoCompra.AnyAsync(x=>x.FacturaId==f.Id&&x.Fecha>p.Fecha,ct))throw new ArgumentException("La fecha no puede preceder a una nota de crédito.");
 await SaldosCompra.ValidarFecha(db, empresa, f.Id, p.Fecha, ct);
 var saldo=(await SaldosCompra.Consultar(db, empresa).SingleAsync(x=>x.Id==f.Id,ct)).Pendiente;var saldoPosterior=saldo+pago.Importe;
 var huella=Hash(new{hash,saldo,activos=activos.OrderBy(x=>x.Id).Select(x=>x.Id),lineas=lineas.Select(x=>new{x.Id,x.CuentaContableId,x.Debe,x.Haber,x.DebeOriginal,x.HaberOriginal})});
 if(!confirmar){await tx.CommitAsync(ct);return new{registrado=false,huella,factura=f.Referencia,proveedor=f.ProveedorNombre,pago.Referencia,pago.Moneda,pago.Importe,pago.SalidaGtq,pago.DeudaCanceladaGtq,pago.DiferenciaGtq,saldoPendiente=saldo,saldoPosterior,asientoNumero=original.Numero};}
 if(p.HuellaEsperada!=huella)throw new InvalidOperationException("El pago o saldo cambió. Revisa nuevamente la reversión.");
 var actor=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
 var max=await db.AsientosContables.Where(x=>x.EmpresaId==empresa).MaxAsync(x=>(int?)x.Numero,ct)??0;if(max==int.MaxValue)throw new InvalidOperationException("Numeración agotada.");
 var asiento=new AsientoContable{EmpresaId=empresa,PeriodoContableId=periodos[0].Id,Numero=max+1,Fecha=p.Fecha,Concepto="Reversión pago · "+pago.Referencia,TipoDocumento="ReversionPago",DocumentoReferencia=pago.Referencia,CreatedBy=actor,Moneda=original.Moneda,TipoCambio=original.TipoCambio,FechaTipoCambio=original.FechaTipoCambio,FuenteTipoCambio=original.FuenteTipoCambio};
 db.AsientosContables.Add(asiento);
 foreach(var l in lineas)db.DetallesAsiento.Add(new(){AsientoContableId=asiento.Id,CuentaContableId=l.CuentaContableId,Linea=l.Linea,Descripcion=l.Descripcion,Debe=l.Haber,Haber=l.Debe,DebeOriginal=l.HaberOriginal,HaberOriginal=l.DebeOriginal});
 var reversion=new ReversionPagoProveedor{EmpresaId=empresa,PagoId=pago.Id,SolicitudId=p.SolicitudId,AsientoId=asiento.Id,Fecha=p.Fecha,Motivo=p.Motivo,Usuario=actor,HuellaSolicitud=hash};
 db.ReversionesPagoProveedor.Add(reversion);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{registrado=true,reversion,asientoNumero=asiento.Numero};
 }
}
