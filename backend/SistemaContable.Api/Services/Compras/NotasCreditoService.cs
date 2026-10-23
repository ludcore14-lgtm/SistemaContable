using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Inventario;
using SistemaContable.Api.DTOs.Inventario;
namespace SistemaContable.Api.Services.Compras;
public sealed class DevolucionLineaRequest { [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Neto {get;set;} [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal ReduccionInventarioGtq {get;set;} public Guid LineaId {get;set;} public Guid BodegaId {get;set;} [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Cantidad {get;set;} }
public sealed class NotaCreditoRequest {
 public string Tratamiento {get;set;}="Devolucion"; public Guid? CuentaBonificacionId {get;set;} public Guid SolicitudId {get;set;} public Guid FacturaId {get;set;} public string Serie {get;set;}=""; public string Numero {get;set;}=""; public string Motivo {get;set;}=""; public DateOnly FechaDocumento {get;set;} public bool DocumentoRevisado {get;set;} public string? HuellaEsperada {get;set;} public DevolucionLineaRequest[] Lineas {get;set;}=[];
}
public sealed class NotasCreditoService(ApplicationDbContext db,MovimientosInventarioService movimientos){
 static DateOnly Hoy=>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6)); static decimal R(decimal n)=>decimal.Round(n,2,MidpointRounding.AwayFromZero); static string Hash(object o)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o))));
 public async Task<object> Opciones(Guid empresa,CancellationToken ct)=>new{proveedores=await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Identificacion,x.MonedaPreferida}).ToListAsync(ct),fecha=Hoy,cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activa&&(x.Tipo==TipoCuenta.Costo||x.Tipo==TipoCuenta.Gasto)&&!db.CuentasContables.Any(h=>h.CuentaPadreId==x.Id)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre}).ToListAsync(ct),facturas=await db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new{x.Id,x.ProveedorId,x.Referencia,x.ProveedorNombre,x.Moneda,x.TipoCambio}).Take(200).ToListAsync(ct),bodegas=await db.Bodegas.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activo).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Nombre}).ToListAsync(ct)};
 public async Task<object> Lineas(Guid empresa,Guid factura,CancellationToken ct)=>await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.FacturaId==factura).Select(l=>new{l.Id,l.Articulo,l.Cantidad,l.Costo,netoDisponible=l.Neto-(db.LineasNotaCreditoCompra.Where(n=>n.LineaFacturaId==l.Id).Sum(n=>(decimal?)n.Neto)??0),disponible=l.Cantidad-(db.LineasNotaCreditoCompra.Where(n=>n.LineaFacturaId==l.Id).Sum(n=>(decimal?)n.Cantidad)??0)}).ToListAsync(ct);
 public async Task<object> Historial(Guid empresa,int pagina,CancellationToken ct){if(pagina<1||pagina>1000000)throw new ArgumentException("Página inválida.");var q=from n in db.NotasCreditoCompra.AsNoTracking() join f in db.FacturasCompra on n.FacturaId equals f.Id join a in db.AsientosContables on n.AsientoId equals a.Id where n.EmpresaId==empresa select new{n.Id,n.Tratamiento,n.CuentaBonificacionId,n.Fecha,n.FechaDocumento,n.Serie,n.Numero,n.Motivo,n.Usuario,n.Neto,n.Iva,n.Total,n.TotalGtq,f.Moneda,f.ProveedorNombre,factura=f.Referencia,asientoNumero=a.Numero,n.CreatedAtUtc};return new{total=await q.CountAsync(ct),items=await q.OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip((pagina-1)*50).Take(50).ToListAsync(ct)};}
 public async Task<object> Procesar(Guid empresa,Guid usuario,NotaCreditoRequest p,bool confirmar,CancellationToken ct){
 p.Serie=(p.Serie??"").Trim().ToUpperInvariant();p.Numero=(p.Numero??"").Trim().TrimStart('0');p.Motivo=(p.Motivo??"").Trim();
 if(p.SolicitudId==Guid.Empty||p.FacturaId==Guid.Empty||!Regex.IsMatch(p.Serie,"^[A-Z0-9-]{1,20}$")||!Regex.IsMatch(p.Numero,"^[1-9][0-9]{0,19}$")||p.Motivo.Length is 0 or >300||p.FechaDocumento==default||p.FechaDocumento>Hoy||!p.DocumentoRevisado||p.Lineas==null||p.Lineas.Length is <1 or >50||p.Lineas.Any(x=>p.Tratamiento=="Devolucion"?(x.Cantidad<=0||x.Cantidad>999999999.9999m||decimal.Round(x.Cantidad,4)!=x.Cantidad||x.Neto!=0||x.ReduccionInventarioGtq!=0):(x.Cantidad!=0||x.BodegaId!=Guid.Empty||x.Neto<=0||x.Neto>999999999999.99m||R(x.Neto)!=x.Neto||x.ReduccionInventarioGtq<0||R(x.ReduccionInventarioGtq)!=x.ReduccionInventarioGtq))||p.Lineas.Select(x=>x.LineaId).Distinct().Count()!=p.Lineas.Length)throw new ArgumentException("Revisa serie, número, fecha, motivo, documento y cantidades de hasta cuatro decimales; cada línea debe aparecer una vez.");
 if(p.Tratamiento is not ("Devolucion" or "Descuento" or "Bonificacion")||(p.Tratamiento!="Bonificacion"&&p.CuentaBonificacionId!=null)||(p.Tratamiento=="Bonificacion"&&(p.CuentaBonificacionId==null||p.Lineas.Any(x=>x.ReduccionInventarioGtq!=0))))throw new ArgumentException("Tratamiento o distribución contable inválidos.");
 var hash=p.Tratamiento=="Devolucion"?Hash(new{empresa,usuario,p.SolicitudId,p.FacturaId,p.Serie,p.Numero,p.Motivo,p.FechaDocumento,p.DocumentoRevisado,Lineas=p.Lineas.Select(x=>new{x.LineaId,x.BodegaId,x.Cantidad})}):Hash(new{empresa,usuario,p.SolicitudId,p.FacturaId,p.Serie,p.Numero,p.Motivo,p.FechaDocumento,p.DocumentoRevisado,p.Tratamiento,p.CuentaBonificacionId,p.Lineas});
 await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);var recurso="inventario-movimientos-"+empresa;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Compras ocupadas', 1;",ct);
 var previa=await db.NotasCreditoCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.SolicitudId==p.SolicitudId,ct);if(previa!=null){if(previa.HuellaSolicitud!=hash)throw new InvalidOperationException("Solicitud ya utilizada con otros datos.");await tx.CommitAsync(ct);return new{registrado=true,nota=previa};}
 var f=await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==p.FacturaId,ct)??throw new ArgumentException("Factura no encontrada en esta empresa.");
 if(p.FechaDocumento<f.Fecha||f.FechaContable>Hoy)throw new ArgumentException("La nota no puede preceder a la factura.");
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct)||!await db.AsientosContables.AnyAsync(x=>x.Id==f.AsientoId&&!x.Anulado,ct))throw new InvalidOperationException("Empresa o factura no vigente.");
 if(await db.NotasCreditoCompra.AnyAsync(x=>x.EmpresaId==empresa&&x.ProveedorId==f.ProveedorId&&x.Serie==p.Serie&&x.Numero==p.Numero,ct))throw new InvalidOperationException("La nota ya está registrada para este proveedor.");
 var cfg=await db.IntegracionesInventario.SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct)??throw new InvalidOperationException("Activa la integración contable.");
 var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=Hoy&&x.FechaFin>=Hoy).ToListAsync(ct);if(periodos.Count!=1)throw new InvalidOperationException("Se requiere un único período abierto para hoy.");
 if(p.Tratamiento=="Bonificacion"&&!await db.CuentasContables.AnyAsync(x=>x.Id==p.CuentaBonificacionId&&x.EmpresaId==empresa&&x.Activa&&(x.Tipo==TipoCuenta.Costo||x.Tipo==TipoCuenta.Gasto),ct))throw new ArgumentException("Selecciona una cuenta de costo o gasto de esta empresa.");
 var anteriores=await db.NotasCreditoCompra.AsNoTracking().Where(x=>x.FacturaId==f.Id).ToListAsync(ct);
 var preparados=new List<(DevolucionLineaRequest Input,LineaFacturaCompra Linea,Guid Articulo,decimal Neto,decimal Valor)>();var stocks=new Dictionary<(Guid,Guid),decimal>();var estados=new Dictionary<Guid,(decimal Cantidad,decimal Valor)>();decimal neto=0,valorInventario=0;
 foreach(var l in p.Lineas){
 var lf=await db.LineasFacturaCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.FacturaId==f.Id&&x.Id==l.LineaId,ct)??throw new ArgumentException("Línea ajena a la factura.");var dev=await db.LineasNotaCreditoCompra.Where(x=>x.LineaFacturaId==lf.Id).ToListAsync(ct);var disponible=lf.Cantidad-dev.Sum(x=>x.Cantidad);if(l.Cantidad>disponible)throw new InvalidOperationException("La cantidad supera lo pendiente de devolver.");
 if(p.Tratamiento!="Devolucion"){
 var restante=lf.Neto-dev.Sum(x=>x.Neto);if(l.Neto>restante)throw new InvalidOperationException("El crédito supera el neto pendiente de la línea.");
 var origen=await db.MovimientosInventario.AsNoTracking().SingleAsync(x=>x.Id==lf.MovimientoId,ct);
 if(p.Tratamiento=="Descuento"){
 if(!estados.ContainsKey(origen.ArticuloId)){var v=await db.ValoracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==origen.ArticuloId,ct)??throw new InvalidOperationException("Artículo sin valoración.");var existencia=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==origen.ArticuloId).SumAsync(x=>(decimal?)x.Cantidad,ct)??0;if(v.CantidadValorada!=existencia)throw new InvalidOperationException("Existencias y valoración no concilian.");estados[origen.ArticuloId]=(v.CantidadValorada,v.ValorTotal);}
 var e=estados[origen.ArticuloId];var previoNeto=anteriores.Sum(x=>x.Neto)+neto;var limite=R(f.NetoGtq*(previoNeto+l.Neto)/f.Neto)-R(f.NetoGtq*previoNeto/f.Neto);
 if(l.ReduccionInventarioGtq>limite||l.ReduccionInventarioGtq>e.Valor||(e.Cantidad==0&&l.ReduccionInventarioGtq!=0))throw new InvalidOperationException("La reducción de inventario supera el descuento convertido o el valor disponible; sin existencias debe ir a costo.");
 estados[origen.ArticuloId]=(e.Cantidad,e.Valor-l.ReduccionInventarioGtq);
 }
 neto+=l.Neto;valorInventario+=l.ReduccionInventarioGtq;preparados.Add((l,lf,origen.ArticuloId,l.Neto,l.ReduccionInventarioGtq));continue;
 }
 var m=await db.MovimientosInventario.AsNoTracking().SingleAsync(x=>x.Id==lf.MovimientoId,ct);var art=await db.Articulos.AsNoTracking().SingleAsync(x=>x.Id==m.ArticuloId&&x.EmpresaId==empresa,ct);var unidad=await db.UnidadesMedida.AsNoTracking().SingleAsync(x=>x.Id==art.UnidadMedidaId,ct);
 if(!art.Activo||!unidad.Activo||!CatalogoInventarioService.TipoProductoValido(art.TipoProducto)||!await db.Bodegas.AnyAsync(x=>x.Id==l.BodegaId&&x.EmpresaId==empresa&&x.Activo,ct))throw new InvalidOperationException("Artículo, unidad y bodega deben estar activos.");if(!unidad.PermiteDecimales&&decimal.Truncate(l.Cantidad)!=l.Cantidad)throw new ArgumentException("La unidad no permite cantidades decimales.");
 var clave=(art.Id,l.BodegaId);if(!stocks.ContainsKey(clave))stocks[clave]=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==art.Id&&x.BodegaId==l.BodegaId).SumAsync(x=>(decimal?)x.Cantidad,ct)??0;if(stocks[clave]<l.Cantidad)throw new InvalidOperationException("Existencias insuficientes para la devolución.");stocks[clave]-=l.Cantidad;
 if(!estados.ContainsKey(art.Id)){var v=await db.ValoracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==art.Id,ct)??throw new InvalidOperationException("Artículo sin valoración.");var existencia=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==art.Id).SumAsync(x=>(decimal?)x.Cantidad,ct)??0;if(v.CantidadValorada!=existencia)throw new InvalidOperationException("Existencias y valoración no concilian.");estados[art.Id]=(v.CantidadValorada,v.ValorTotal);}
 var estado=estados[art.Id];if(estado.Cantidad<l.Cantidad)throw new InvalidOperationException("Valoración insuficiente.");var valor=l.Cantidad==estado.Cantidad?estado.Valor:decimal.Round(estado.Valor*(l.Cantidad/estado.Cantidad),8,MidpointRounding.AwayFromZero);estados[art.Id]=(estado.Cantidad-l.Cantidad,estado.Valor-valor);
 var importe=l.Cantidad==disponible?lf.Neto-dev.Sum(x=>x.Neto):(dev.Any(x=>x.Cantidad==0)?R((lf.Neto-dev.Sum(x=>x.Neto))*l.Cantidad/disponible):R(lf.Neto*(dev.Sum(x=>x.Cantidad)+l.Cantidad)/lf.Cantidad)-dev.Sum(x=>x.Neto));if(importe<0)throw new InvalidOperationException("Importe de devolución inválido.");neto+=importe;valorInventario+=valor;preparados.Add((l,lf,art.Id,importe,valor));
 }
 var netoAnterior=anteriores.Sum(x=>x.Neto);if(neto<=0||netoAnterior+neto>f.Neto)throw new InvalidOperationException("El crédito debe ser positivo y no superar el neto original.");
 var iva=R(f.Iva*(netoAnterior+neto)/f.Neto)-anteriores.Sum(x=>x.Iva);var netoGtq=R(f.NetoGtq*(netoAnterior+neto)/f.Neto)-anteriores.Sum(x=>x.NetoGtq);var ivaGtq=R(f.IvaGtq*(netoAnterior+neto)/f.Neto)-anteriores.Sum(x=>x.IvaGtq);var total=neto+iva;var totalGtq=netoGtq+ivaGtq;
 if(valorInventario>cfg.ValorBase)throw new InvalidOperationException("El ajuste supera el valor integrado.");
 if(totalGtq<=0)throw new InvalidOperationException("El importe convertido debe ser al menos un centavo.");
 var costoSalida=R(cfg.ValorBase)-R(cfg.ValorBase-valorInventario);var diferencia=netoGtq-costoSalida;
 var cuentaDif=p.Tratamiento=="Bonificacion"?p.CuentaBonificacionId!.Value:p.Tratamiento=="Descuento"?cfg.SalidaId:diferencia>=0?cfg.PositivoId:cfg.NegativoId;var ids=new[]{f.CuentaProveedorId,f.CuentaIvaId??f.CuentaProveedorId,cfg.SalidaId,cfg.InventarioId,cuentaDif}.Distinct().ToArray();if(await db.CuentasContables.CountAsync(x=>x.EmpresaId==empresa&&x.Activa&&ids.Contains(x.Id),ct)!=ids.Length||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId!=null&&ids.Contains(x.CuentaPadreId.Value),ct))throw new InvalidOperationException("Las cuentas deben seguir activas y ser de movimiento.");
 var pagado = await db.PagosProveedor
    .Where(x =>
        x.FacturaId == f.Id &&
        !db.ReversionesPagoProveedor.Any(
            rv => rv.PagoId == x.Id))
    .SumAsync(x => (decimal?)x.Importe, ct) ?? 0;

var aplicacionesSalientes = await db.AplicacionesSaldoProveedor
    .AsNoTracking()
    .Where(x =>
        x.EmpresaId == empresa &&
        x.FacturaOrigenId == f.Id)
    .SumAsync(x => (decimal?)x.Importe, ct) ?? 0;

var aplicacionesEntrantes = await db.AplicacionesSaldoProveedor
    .AsNoTracking()
    .Where(x =>
        x.EmpresaId == empresa &&
        x.FacturaDestinoId == f.Id)
    .SumAsync(x => (decimal?)x.Importe, ct) ?? 0;

var saldo = (await SaldosCompra.Consultar(db, empresa).SingleAsync(x => x.Id == f.Id, ct)).Pendiente;
await SaldosCompra.ValidarFecha(db, empresa, f.Id, Hoy, ct);

// A credit may exceed the unpaid balance: the excess is supplier credit.
// Cumulative line amounts and quantities are already capped by the original invoice.

var huella = Hash(new
{
    hash,
    fechaContable = Hoy,
    saldo,
    aplicacionesSalientes,
    aplicacionesEntrantes,
    neto,
    iva,
    netoGtq,
    ivaGtq,
    costoSalida,
    cfg.ValorBase,
    cfg.InventarioId,
    cfg.SalidaId,
    cfg.PositivoId,
    cfg.NegativoId,
    periodo = periodos[0].Id,
    stocks = stocks
        .OrderBy(x => x.Key.Item1)
        .ThenBy(x => x.Key.Item2)
        .Select(x => new
        {
            articulo = x.Key.Item1,
            bodega = x.Key.Item2,
            x.Value
        }),
    estados = estados
        .OrderBy(x => x.Key)
        .Select(x => new
        {
            x.Key,
            x.Value.Cantidad,
            x.Value.Valor
        })
});
 if(!confirmar){await tx.CommitAsync(ct);return new{distribucion=estados.Select(e=>new{articulo=preparados.First(l=>l.Articulo==e.Key).Linea.Articulo,cantidadValorada=e.Value.Cantidad,valorAnterior=e.Value.Valor+preparados.Where(l=>l.Articulo==e.Key).Sum(l=>l.Valor),valorNuevo=e.Value.Valor}),huella,moneda=f.Moneda,f.TipoCambio,neto,iva,total,totalGtq,costoSalida,diferencia,saldoPosterior=saldo-total,fechaContable=Hoy};}
 if(p.HuellaEsperada!=huella)throw new InvalidOperationException("Los datos, existencias o saldos cambiaron. Revisa nuevamente.");
 var actor=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);var nota=new NotaCreditoCompra{EmpresaId=empresa,ProveedorId=f.ProveedorId,FacturaId=f.Id,SolicitudId=p.SolicitudId,Fecha=Hoy,FechaDocumento=p.FechaDocumento,Serie=p.Serie,Numero=p.Numero,Motivo=p.Motivo,Usuario=actor,HuellaSolicitud=hash,Tratamiento=p.Tratamiento,CuentaBonificacionId=p.CuentaBonificacionId,Neto=neto,Iva=iva,Total=total,NetoGtq=netoGtq,IvaGtq=ivaGtq,TotalGtq=totalGtq};var lineasNota=new List<LineaNotaCreditoCompra>();
 foreach(var l in preparados){
 if(p.Tratamiento!="Devolucion"){
 var ln=new LineaNotaCreditoCompra{NotaId=nota.Id,LineaFacturaId=l.Linea.Id,Cantidad=0,Neto=l.Neto,ReduccionInventarioGtq=l.Valor};
 if(p.Tratamiento=="Descuento"){var v=await db.ValoracionesInventario.SingleAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==l.Articulo,ct);ln.ValorAnterior=v.ValorTotal;ln.CantidadValorada=v.CantidadValorada;v.ValorTotal-=l.Valor;ln.ValorNuevo=v.ValorTotal;}
 lineasNota.Add(ln);continue;
 }
 var mov=await movimientos.RegistrarEnTransaccionAsync(empresa,usuario,new MovimientoInventarioRequest{SolicitudId=Guid.NewGuid(),Tipo="Salida",ArticuloId=l.Articulo,BodegaOrigenId=l.Input.BodegaId,Cantidad=l.Input.Cantidad,Motivo="Devolución proveedor: "+p.Motivo.Substring(0,Math.Min(278,p.Motivo.Length)),Referencia=p.Serie+"-"+p.Numero},ct);lineasNota.Add(new(){NotaId=nota.Id,LineaFacturaId=l.Linea.Id,MovimientoId=mov.Id,Cantidad=l.Input.Cantidad,Neto=l.Neto});}
 var max=await db.AsientosContables.Where(x=>x.EmpresaId==empresa).MaxAsync(x=>(int?)x.Numero,ct)??0;if(max==int.MaxValue)throw new InvalidOperationException("Numeración agotada.");var a=new AsientoContable{EmpresaId=empresa,PeriodoContableId=periodos[0].Id,Fecha=Hoy,Numero=max+1,Concepto="Nota crédito proveedor · "+p.Serie+"-"+p.Numero,TipoDocumento="NotaCreditoCompra",DocumentoReferencia=p.Serie+"-"+p.Numero,CreatedBy=actor,Moneda="GTQ",TipoCambio=1,FechaTipoCambio=f.FechaContable,FuenteTipoCambio="Compra original "+f.Moneda+"; tasa "+f.TipoCambio.ToString(System.Globalization.CultureInfo.InvariantCulture)};nota.AsientoId=a.Id;db.AsientosContables.Add(a);int orden=0;void L(Guid cuenta,decimal debe,decimal haber){if(debe!=0||haber!=0)db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=cuenta,Linea=++orden,Debe=debe,Haber=haber,DebeOriginal=debe,HaberOriginal=haber});}
 L(f.CuentaProveedorId,totalGtq,0);if(f.CuentaIvaId.HasValue)L(f.CuentaIvaId.Value,0,ivaGtq);L(p.Tratamiento=="Devolucion"?cfg.SalidaId:cfg.InventarioId,0,costoSalida);L(cuentaDif,diferencia<0?-diferencia:0,diferencia>0?diferencia:0);if(p.Tratamiento=="Descuento"&&valorInventario>0){cfg.ValorBase-=valorInventario;db.AsientosInventario.Add(new(){EmpresaId=empresa,Origen="NotaCredito",DocumentoId=nota.Id,AsientoId=a.Id,VariacionValor=-valorInventario,ImporteContable=-costoSalida,ValorBaseFinal=cfg.ValorBase});}
 db.NotasCreditoCompra.Add(nota);db.LineasNotaCreditoCompra.AddRange(lineasNota);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{registrado=true,nota,asientoNumero=a.Numero};
 }
}
