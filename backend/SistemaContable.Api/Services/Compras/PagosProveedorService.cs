using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Compras;
public sealed class PagoProveedorRequest {
 public Guid SolicitudId {get;set;}
 public Guid FacturaId {get;set;}
 public DateOnly Fecha {get;set;}
 public Guid CuentaSalidaId {get;set;}
 public string Referencia {get;set;}="";
 public string Metodo {get;set;}="Transferencia";
 [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Importe {get;set;}
 [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal TipoCambio {get;set;}=1;
 public string? HuellaEsperada {get;set;}
}
public sealed class PagosProveedorService(ApplicationDbContext db) {
 static DateOnly Hoy=>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
 static decimal R(decimal n)=>decimal.Round(n,2,MidpointRounding.AwayFromZero);
 static string Hash(object o)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o))));
 static bool EsCuentaGtq(string c)=>c is "1.1.1.1" or "1.1.2.1"||c.StartsWith("1.1.1.1.")||c.StartsWith("1.1.2.1.");
 public async Task<object> Opciones(Guid empresa, CancellationToken ct)
{
    var cuentas = await db.CuentasContables
        .AsNoTracking()
        .Where(x =>
            x.EmpresaId == empresa &&
            x.Activa &&
            x.Tipo == TipoCuenta.Activo &&
            !db.CuentasContables.Any(h => h.CuentaPadreId == x.Id))
        .OrderBy(x => x.Codigo)
        .Select(x => new
        {
            x.Id,
            x.Codigo,
            x.Nombre
        })
        .ToListAsync(ct);

    var q = from f in db.FacturasCompra.AsNoTracking()
        join saldo in SaldosCompra.Consultar(db, empresa) on f.Id equals saldo.Id
        where f.EmpresaId == empresa && saldo.Pendiente > 0
        select new { f.Id, f.ProveedorId, f.Referencia, f.ProveedorNombre, f.Moneda, f.TipoCambio, f.FechaContable, f.Vencimiento, f.Total, saldoPendiente = saldo.Pendiente };

    return new
    {
        proveedores=await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Identificacion,x.MonedaPreferida}).ToListAsync(ct),
        fecha = Hoy,
        cuentas = cuentas.Where(x => EsCuentaGtq(x.Codigo)),
        total = await q.CountAsync(ct),
        facturas = await q
            .OrderBy(x => x.Vencimiento)
            .ThenBy(x => x.Id)
            .Take(200)
            .ToListAsync(ct)
    };
}
 public async Task<object> Historial(Guid empresa,int pagina,CancellationToken ct){
 if(pagina<1||pagina>1000000)throw new ArgumentException("Página inválida.");
 var q=from p in db.PagosProveedor.AsNoTracking() join f in db.FacturasCompra on p.FacturaId equals f.Id join a in db.AsientosContables on p.AsientoId equals a.Id join c in db.CuentasContables on p.CuentaSalidaId equals c.Id where p.EmpresaId==empresa select new{reversion=db.ReversionesPagoProveedor.Where(rv=>rv.PagoId==p.Id).Select(rv=>new{rv.Fecha,rv.Motivo,rv.Usuario,asientoNumero=db.AsientosContables.Where(ar=>ar.Id==rv.AsientoId).Select(ar=>ar.Numero).Single()}).FirstOrDefault(),p.Id,p.Fecha,p.Referencia,p.Metodo,p.Moneda,p.Importe,p.TipoCambio,p.SalidaGtq,p.DeudaCanceladaGtq,p.DiferenciaGtq,p.Usuario,p.CreatedAtUtc,factura=f.Referencia,f.ProveedorNombre,asientoNumero=a.Numero,cuenta=c.Codigo+" · "+c.Nombre};
 return new{pagina,total=await q.CountAsync(ct),items=await q.OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip((pagina-1)*50).Take(50).ToListAsync(ct)};
 }
 public async Task<object> Procesar(Guid empresa,Guid usuario,PagoProveedorRequest p,bool confirmar,CancellationToken ct){
 p.Referencia=(p.Referencia??"").Trim().ToUpperInvariant();
 if(p.SolicitudId==Guid.Empty||p.FacturaId==Guid.Empty||p.Referencia.Length is 0 or >100||p.Fecha==default||p.Fecha>Hoy)throw new ArgumentException("Indica factura, fecha no futura y referencia de pago hasta 100 caracteres.");
 if(p.Importe<=0||p.Importe>9999999999999999.99m||R(p.Importe)!=p.Importe)throw new ArgumentException("El abono debe ser positivo y tener hasta dos decimales.");
 if(p.TipoCambio<=0||p.TipoCambio>9999.999999m||decimal.Round(p.TipoCambio,6)!=p.TipoCambio)throw new ArgumentException("Tipo de cambio positivo de hasta seis decimales requerido.");
 if(p.Metodo is not ("Transferencia" or "Deposito" or "Cheque" or "Efectivo"))throw new ArgumentException("Selecciona el medio de pago.");
 var hash=Hash(new{empresa,usuario,p.SolicitudId,p.FacturaId,p.Fecha,p.CuentaSalidaId,p.Referencia,p.Metodo,p.Importe,p.TipoCambio});
 await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
 var recurso="inventario-movimientos-"+empresa;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Contabilidad ocupada', 1;",ct);
 var anterior=await db.PagosProveedor.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.SolicitudId==p.SolicitudId,ct);
 if(anterior!=null){if(anterior.HuellaSolicitud!=hash)throw new InvalidOperationException("La solicitud ya se utilizó con otros datos.");await tx.CommitAsync(ct);return new{registrado=true,pago=anterior};}
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new InvalidOperationException("Empresa inactiva.");
 var f=await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==p.FacturaId,ct)??throw new ArgumentException("Factura no encontrada en esta empresa.");
 if(p.Fecha<f.FechaContable||await db.PagosProveedor.AnyAsync(x=>x.FacturaId==f.Id&&x.Fecha>p.Fecha,ct))throw new ArgumentException("La fecha no puede ser anterior a la factura ni a sus abonos anteriores.");
 if(await (from rv in db.ReversionesPagoProveedor join pg in db.PagosProveedor on rv.PagoId equals pg.Id where pg.FacturaId==f.Id&&rv.Fecha>p.Fecha select rv.Id).AnyAsync(ct))throw new ArgumentException("La fecha no puede ser anterior a las reversiones de esta factura.");
 if(f.Moneda=="GTQ"&&p.TipoCambio!=1)throw new ArgumentException("Las facturas GTQ requieren tasa 1.");
 if(!await db.AsientosContables.AnyAsync(x=>x.Id==f.AsientoId&&!x.Anulado,ct))throw new InvalidOperationException("El asiento de la factura no está vigente.");
 var anteriores=await db.PagosProveedor.AsNoTracking().Where(x=>x.FacturaId==f.Id&&!db.ReversionesPagoProveedor.Any(rv=>rv.PagoId==x.Id)).ToListAsync(ct);
 var creditos=await db.NotasCreditoCompra.Where(x=>x.FacturaId==f.Id).ToListAsync(ct);if(creditos.Any(x=>x.Fecha>p.Fecha))throw new ArgumentException("La fecha no puede preceder a una nota de crédito.");
 var pagado = anteriores.Sum(x => x.Importe);
var cancelado = anteriores.Sum(x => x.DeudaCanceladaGtq);

var saldoContable = await SaldosCompra.Consultar(db, empresa).SingleAsync(x => x.Id == f.Id, ct);
var saldo = saldoContable.Pendiente;
await SaldosCompra.ValidarFecha(db, empresa, f.Id, p.Fecha, ct);


 if(p.Importe>saldo)throw new InvalidOperationException("El abono supera el saldo pendiente de la factura.");
 if(await db.PagosProveedor.AnyAsync(x=>x.EmpresaId==empresa&&x.CuentaSalidaId==p.CuentaSalidaId&&x.Referencia==p.Referencia,ct))throw new InvalidOperationException("La referencia de pago ya está registrada en esa cuenta.");
 if(await db.AnticiposProveedor.AnyAsync(x=>x.EmpresaId==empresa&&x.CuentaSalidaId==p.CuentaSalidaId&&x.Referencia==p.Referencia,ct))throw new InvalidOperationException("El comprobante ya está registrado como anticipo en esa cuenta.");
 var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=p.Fecha&&x.FechaFin>=p.Fecha).ToListAsync(ct);
 if(periodos.Count!=1)throw new InvalidOperationException("Debe existir un único período abierto para el pago.");
 var salida=await db.CuentasContables.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==p.CuentaSalidaId&&x.Activa&&x.Tipo==TipoCuenta.Activo,ct);
 if(salida==null||!EsCuentaGtq(salida.Codigo)||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId==salida.Id,ct))throw new ArgumentException("Selecciona una cuenta de movimiento activa de caja/bancos GTQ.");
 if(p.Metodo is "Transferencia" or "Deposito" or "Cheque" && !(salida.Codigo=="1.1.2.1"||salida.Codigo.StartsWith("1.1.2.1.")))throw new ArgumentException("Los pagos por transferencia, depósito o cheque requieren una cuenta bancaria GTQ.");
 var proveedor=await db.CuentasContables.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==f.CuentaProveedorId&&x.Activa&&x.Tipo==TipoCuenta.Pasivo,ct);
 if(proveedor==null||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId==proveedor.Id,ct))throw new InvalidOperationException("La cuenta de proveedores de la factura debe seguir activa y ser de movimiento.");
 // El último abono absorbe los centavos remanentes del valor contable original.
 var deuda=f.Moneda == "GTQ" ? p.Importe : p.Importe==saldo ? saldoContable.PendienteGtq : R(saldoContable.PendienteGtq*(p.Importe/saldo));
 var salidaGtq=R(p.Importe*p.TipoCambio);var diferencia=salidaGtq-deuda;
 if(salidaGtq<=0||salidaGtq>9999999999999999.99m||deuda<0||Math.Abs(diferencia)>9999999999999999.99m)throw new ArgumentException("Importe convertido fuera de rango.");
 CuentaContable? cambio=null;
 if(diferencia!=0){var codigo=diferencia>0?"6.2":"4.3";var tipo=diferencia>0?TipoCuenta.Gasto:TipoCuenta.Ingreso;cambio=await db.CuentasContables.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Codigo==codigo&&x.Activa&&x.Tipo==tipo,ct);if(cambio==null||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId==cambio.Id,ct))throw new InvalidOperationException("Revisa la cuenta activa de diferencial cambiario "+codigo+".");}
 var revision=Hash(new{hash,pagado,cancelado,saldo,deuda,salidaGtq,diferencia,cuentaCambio=cambio?.Id});
 if(!confirmar){await tx.CommitAsync(ct);return new{registrado=false,huella=revision,factura=f.Referencia,proveedor=f.ProveedorNombre,moneda=f.Moneda,importe=p.Importe,saldoPendiente=saldo,saldoPosterior=saldo-p.Importe,deudaCanceladaGtq=deuda,salidaGtq,diferenciaGtq=diferencia,cuentaSalida=salida.Codigo+" · "+salida.Nombre,cuentaDiferencia=cambio==null?null:cambio.Codigo+" · "+cambio.Nombre};}
 if(p.HuellaEsperada!=revision)throw new InvalidOperationException("El saldo o los datos cambiaron. Revisa nuevamente el pago.");
 var actor=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
 var max=await db.AsientosContables.Where(x=>x.EmpresaId==empresa).MaxAsync(x=>(int?)x.Numero,ct)??0;if(max==int.MaxValue)throw new InvalidOperationException("Numeración agotada.");
 var a=new AsientoContable{EmpresaId=empresa,PeriodoContableId=periodos[0].Id,Numero=max+1,Fecha=p.Fecha,Concepto="Pago proveedor · "+f.Referencia,TipoDocumento="PagoProveedor",DocumentoReferencia=p.Referencia,CreatedBy=actor,Moneda="GTQ",TipoCambio=1,FechaTipoCambio=p.Fecha,FuenteTipoCambio="Pago documentado: "+f.Moneda+" · tasa "+p.TipoCambio.ToString(System.Globalization.CultureInfo.InvariantCulture)};
 db.AsientosContables.Add(a);
 void Linea(Guid cuenta,int n,decimal debe,decimal haber)=>db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=cuenta,Linea=n,Debe=debe,Haber=haber,DebeOriginal=debe,HaberOriginal=haber});
 if(deuda>0)Linea(f.CuentaProveedorId,1,deuda,0);Linea(salida.Id,2,0,salidaGtq);
 if(cambio!=null)Linea(cambio.Id,3,diferencia>0?diferencia:0,diferencia<0?-diferencia:0);
 var pago=new PagoProveedor{EmpresaId=empresa,FacturaId=f.Id,SolicitudId=p.SolicitudId,AsientoId=a.Id,CuentaSalidaId=salida.Id,CuentaDiferenciaId=cambio?.Id,Fecha=p.Fecha,Referencia=p.Referencia,Metodo=p.Metodo,Moneda=f.Moneda,Importe=p.Importe,TipoCambio=p.TipoCambio,SalidaGtq=salidaGtq,DeudaCanceladaGtq=deuda,DiferenciaGtq=diferencia,Usuario=actor,HuellaSolicitud=hash};
 db.PagosProveedor.Add(pago);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{registrado=true,pago,asientoNumero=a.Numero};
 }
}
