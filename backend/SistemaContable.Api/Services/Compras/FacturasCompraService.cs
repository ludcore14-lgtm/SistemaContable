using System.Data;
using SistemaContable.Api.Services.Inventario;
using SistemaContable.Api.DTOs.Inventario;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Compras;
public sealed class FacturaCompraRequest {
 public Guid SolicitudId {get;set;}
 public Guid ProveedorId {get;set;}
 public string Referencia {get;set;}="";
 public DateOnly Fecha {get;set;}
 public DateOnly FechaContable {get;set;}
 public bool ConEntradaMercancia {get;set;}
 public bool EsFel {get;set;}
 public string? AutorizacionFel {get;set;}
 public string? SerieFel {get;set;}
 public string? NumeroFel {get;set;}
 public string? TipoDte {get;set;}

 public LineaEntradaCompraRequest[] Entradas {get;set;}=[];
 public DateOnly Vencimiento {get;set;}
 public string Moneda {get;set;}="GTQ";
 [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal TipoCambio {get;set;}=1;
 public string Tratamiento {get;set;}="General";
 public string MotivoFiscal {get;set;}="";
 public bool CreditoFiscalConfirmado {get;set;}
 public Guid CuentaProveedorId {get;set;}
 public Guid? CuentaIvaId {get;set;}
 public Guid[] Movimientos {get;set;}=[];
 public string? HuellaEsperada {get;set;}
}
public sealed class LineaEntradaCompraRequest {
 public Guid ArticuloId {get;set;}
 public Guid BodegaId {get;set;}
 [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Cantidad {get;set;}
 [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Costo {get;set;}
}
public sealed class FacturasCompraService(ApplicationDbContext db, MovimientosInventarioService movimientos) {
 public async Task<object> Anular(Guid empresa,Guid usuario,Guid id,string motivo,bool confirmado,CancellationToken ct) {
 motivo=(motivo??"").Trim();if(motivo.Length is 0 or >300||!confirmado)throw new ArgumentException("Indica motivo y confirma la anulación del proveedor y devolución de mercancía.");
 await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await Bloquear(empresa,ct);
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new InvalidOperationException("Empresa inactiva.");
 var f=await db.FacturasCompra.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new KeyNotFoundException("Factura no encontrada.");var asiento=await db.AsientosContables.SingleAsync(x=>x.EmpresaId==empresa&&x.Id==f.AsientoId,ct);
 if(asiento.Anulado)throw new InvalidOperationException("La factura ya está anulada.");
 if(await db.PeriodosContables.AnyAsync(x=>x.Id==asiento.PeriodoContableId&&x.Cerrado,ct))throw new InvalidOperationException("El período de la factura está cerrado.");
 if(await db.PagosProveedor.AnyAsync(x=>x.FacturaId==id&&!db.ReversionesPagoProveedor.Any(v=>v.PagoId==x.Id),ct)||await db.NotasCreditoCompra.AnyAsync(x=>x.FacturaId==id,ct)||await SaldosCompra.AplicacionesVigentes(db,empresa).AnyAsync(x=>x.FacturaId==id,ct)||await db.AplicacionesSaldoProveedor.AnyAsync(x=>x.FacturaDestinoId==id||x.FacturaOrigenId==id,ct))throw new InvalidOperationException("Resuelve primero pagos, anticipos, notas de crédito o aplicaciones de saldo vinculadas.");
 var lineas=await db.LineasFacturaCompra.Where(x=>x.EmpresaId==empresa&&x.FacturaId==id).ToListAsync(ct);if(lineas.Count==0)throw new InvalidOperationException("Faltan las recepciones vinculadas.");
 foreach(var l in lineas)await movimientos.DevolverCompraAsync(empresa,usuario,l.MovimientoId,f.Referencia,motivo,ct);
 var actor=await db.Usuarios.SingleAsync(x=>x.Id==usuario&&x.Activo,ct);asiento.Anulado=true;asiento.FechaAnulacionUtc=DateTimeOffset.UtcNow;asiento.AnuladoPor=actor.NombreUsuario;asiento.MotivoAnulacion=motivo;
 await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return await Detalle(empresa,id,ct);
 }
 static DateOnly Hoy=>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
 static decimal R(decimal v)=>decimal.Round(v,2,MidpointRounding.AwayFromZero);
 static string Huella(object o)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o))));
 async Task Bloquear(Guid empresa,CancellationToken ct){var recurso="inventario-movimientos-"+empresa;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Compras ocupadas', 1;",ct);}
 public async Task<object> Opciones(Guid empresa,CancellationToken ct){
 var proveedores=await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activo).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Identificacion,x.MonedaPreferida}).ToListAsync(ct);
 var cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activa&&!db.CuentasContables.Any(h=>h.CuentaPadreId==x.Id)&&(x.Tipo==TipoCuenta.Activo||x.Tipo==TipoCuenta.Pasivo)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Tipo}).ToListAsync(ct);
 return new{fecha=Hoy,proveedores,cuentas,inventario=await movimientos.OpcionesAsync(empresa,ct)};
 }
 public async Task<object> Pendientes(Guid empresa,CancellationToken ct){
 var q=from m in db.MovimientosInventario.AsNoTracking() join c in db.CostosMovimientosInventario on m.Id equals c.MovimientoId join l in db.AsientosInventario on m.Id equals l.DocumentoId join a in db.Articulos on m.ArticuloId equals a.Id
 where m.EmpresaId==empresa&&m.Tipo=="Entrada"&&!m.EsAjuste&&l.EmpresaId==empresa&&l.Origen=="Movimiento"&&l.ImporteContable>0&&!db.LineasFacturaCompra.Any(x=>x.MovimientoId==m.Id)&&!db.CorreccionesCostosInventario.Any(x=>x.MovimientoId==m.Id)
 orderby m.Numero descending select new{m.Id,m.Numero,m.CreatedAtUtc,articulo=a.Codigo+" · "+a.Nombre,m.Cantidad,c.CostoDocumento,moneda=c.MonedaDocumento,c.TipoCambio,importeGtq=l.ImporteContable,m.Referencia};
 return new{total=await q.CountAsync(ct),items=await q.Take(200).ToListAsync(ct)};
 }
 public async Task<object> Historial(Guid empresa,int pagina,CancellationToken ct){
 if(pagina<1||pagina>1000000)throw new ArgumentException("Página inválida.");
 var q=db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa);
 var saldos=SaldosCompra.Consultar(db,empresa);
 return new{pagina,total=await q.CountAsync(ct),items=await q.OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip((pagina-1)*50).Take(50).Select(f=>new{f.Id,anulada=db.AsientosContables.Any(a=>a.Id==f.AsientoId&&a.Anulado),f.Referencia,f.ProveedorNombre,f.Fecha,f.FechaContable,f.Vencimiento,f.Moneda,f.TipoCambio,f.Tratamiento,f.Neto,f.Iva,f.Total,f.TotalGtq,f.AsientoId,f.Usuario,acreditado=db.NotasCreditoCompra.Where(n=>n.FacturaId==f.Id).Sum(n=>(decimal?)n.Total)??0,pagado=db.PagosProveedor.Where(p=>p.FacturaId==f.Id&&!db.ReversionesPagoProveedor.Any(rv=>rv.PagoId==p.Id)).Sum(p=>(decimal?)p.Importe)??0,saldoPendiente=saldos.Where(s=>s.Id==f.Id).Select(s=>s.Pendiente).Single()}).ToListAsync(ct)};
 }
 public async Task<object> Detalle(Guid empresa,Guid id,CancellationToken ct){var f=await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new KeyNotFoundException("Factura no encontrada.");return new{factura=f,anulacion=await db.AsientosContables.Where(x=>x.Id==f.AsientoId).Select(x=>new{x.Anulado,x.MotivoAnulacion,x.AnuladoPor,x.FechaAnulacionUtc}).SingleAsync(ct),asientoNumero=await db.AsientosContables.Where(x=>x.EmpresaId==empresa&&x.Id==f.AsientoId).Select(x=>x.Numero).SingleAsync(ct),lineas=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.FacturaId==id).OrderBy(x=>x.MovimientoNumero).ToListAsync(ct)};}
 public async Task<object> Procesar(Guid empresa,Guid usuario,FacturaCompraRequest p,bool confirmar,CancellationToken ct){
 if(p.SolicitudId==Guid.Empty||p.Movimientos==null||p.Entradas==null)throw new ArgumentException("Solicitud inválida.");
 if(p.ConEntradaMercancia ? p.Movimientos.Length!=0||p.Entradas.Length is <1 or >50 : p.Entradas.Length!=0||p.Movimientos.Length is <1 or >50||p.Movimientos.Distinct().Count()!=p.Movimientos.Length)throw new ArgumentException("Selecciona de 1 a 50 líneas de una sola modalidad.");
 if(p.FechaContable==default)p.FechaContable=p.Fecha;
 ValidarFel(p);
 p.Referencia=(p.Referencia??"").Trim().ToUpperInvariant();p.MotivoFiscal=(p.MotivoFiscal??"").Trim();
 if(p.Referencia.Length is 0 or >100||p.MotivoFiscal.Length>300)throw new ArgumentException("Referencia obligatoria hasta 100 caracteres; motivo hasta 300.");
 if(p.Fecha==default||p.Fecha>Hoy||p.Vencimiento<p.Fecha||p.FechaContable<p.Fecha||p.FechaContable>Hoy)throw new ArgumentException("Revisa fecha y vencimiento. La fecha contable no puede ser futura.");
 if(p.Moneda is not ("GTQ" or "USD")||p.TipoCambio<=0||p.TipoCambio>9999.999999m||decimal.Round(p.TipoCambio,6)!=p.TipoCambio||p.Moneda=="GTQ"&&p.TipoCambio!=1)throw new ArgumentException("Moneda o tasa inválida (hasta seis decimales).");
 if(p.Tratamiento is not ("General" or "Pequeno" or "Exenta"))throw new ArgumentException("Selecciona el tratamiento fiscal.");
 if(p.Tratamiento=="General"&&!p.CreditoFiscalConfirmado)throw new ArgumentException("Confirma que el IVA documentado procede como crédito fiscal. Los casos no recuperables requieren un flujo específico.");
 if(p.Tratamiento!="General"&&(p.MotivoFiscal.Length==0||p.CuentaIvaId!=null||p.CreditoFiscalConfirmado))throw new ArgumentException("Pequeño contribuyente/exenta requiere referencia fiscal y no admite crédito de IVA.");
 var hash=Huella(new{empresa,usuario,p.SolicitudId,p.ProveedorId,p.Referencia,p.Fecha,p.FechaContable,p.ConEntradaMercancia,p.EsFel,p.AutorizacionFel,p.SerieFel,p.NumeroFel,p.TipoDte,p.Entradas,p.Vencimiento,p.Moneda,p.TipoCambio,p.Tratamiento,p.MotivoFiscal,p.CreditoFiscalConfirmado,p.CuentaProveedorId,p.CuentaIvaId,movimientos=p.Movimientos.Order().ToArray()});
 await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await Bloquear(empresa,ct);
 var previa=await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.SolicitudId==p.SolicitudId,ct);
 if(previa!=null){if(previa.HuellaSolicitud!=hash)throw new InvalidOperationException("La solicitud ya fue usada con otros datos.");await tx.CommitAsync(ct);return new{registrada=true,factura=previa};}
 if(p.ConEntradaMercancia&&p.FechaContable!=Hoy)throw new ArgumentException("La factura con entrada registra la mercancía en la fecha actual de Guatemala. La fecha del proveedor puede ser anterior.");
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new InvalidOperationException("Empresa inactiva.");
 var proveedor=await db.Proveedores.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==p.ProveedorId&&x.Activo,ct)??throw new ArgumentException("Selecciona un proveedor activo de esta empresa.");
 if(p.EsFel){
 if(string.IsNullOrWhiteSpace(proveedor.Identificacion))throw new ArgumentException("Completa el NIT o identificación del proveedor antes de registrar FEL.");
 if(await db.FacturasCompra.AnyAsync(x=>x.EmpresaId==empresa&&((p.AutorizacionFel!=null&&(x.AutorizacionFel==p.AutorizacionFel||x.Referencia==p.AutorizacionFel))||x.ProveedorId==p.ProveedorId&&x.SerieFel==p.SerieFel&&x.NumeroFel==p.NumeroFel),ct))throw new InvalidOperationException("El UUID o la serie y número FEL ya están registrados. Revisa la factura existente.");
 }
 if(await db.FacturasCompra.AnyAsync(x=>x.EmpresaId==empresa&&x.ProveedorId==p.ProveedorId&&x.Referencia==p.Referencia,ct))throw new InvalidOperationException("La referencia de factura ya está registrada para este proveedor.");
 var cfg=await db.IntegracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct)??throw new InvalidOperationException("Activa primero la integración contable de inventario.");
 var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=p.FechaContable&&x.FechaFin>=p.FechaContable).ToListAsync(ct);
 if(periodos.Count!=1)throw new InvalidOperationException("Debe existir un único período abierto para la fecha contable.");
 if(p.CuentaProveedorId==cfg.EntradaGtqId||p.CuentaProveedorId==cfg.EntradaUsdId)throw new ArgumentException("La cuenta del proveedor no puede ser una cuenta de recepciones pendientes.");
 var cuentaPendiente=p.Moneda=="USD"?cfg.EntradaUsdId:cfg.EntradaGtqId;
 var ids=new List<Guid>{cuentaPendiente,p.CuentaProveedorId};if(p.Tratamiento=="General"){if(p.CuentaIvaId==null)throw new ArgumentException("Selecciona la cuenta de IVA crédito fiscal.");ids.Add(p.CuentaIvaId.Value);}
 var cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activa&&ids.Contains(x.Id)).ToListAsync(ct);
 if(ids.Distinct().Count()!=ids.Count||cuentas.Count!=ids.Count||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId!=null&&ids.Contains(x.CuentaPadreId.Value),ct)||cuentas.Single(x=>x.Id==p.CuentaProveedorId).Tipo!=TipoCuenta.Pasivo||p.CuentaIvaId!=null&&(p.CuentaIvaId==cfg.InventarioId||cuentas.Single(x=>x.Id==p.CuentaIvaId).Tipo!=TipoCuenta.Activo))throw new ArgumentException("Selecciona cuentas distintas, activas, de movimiento: proveedor de pasivo e IVA de activo.");
 var lineas=p.ConEntradaMercancia?await PrepararEntradas(empresa,p,cfg.ValorBase,ct):new List<LineaFacturaCompra>();
 foreach(var id in p.Movimientos.Order()){
 var m=await db.MovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct);
 if(m==null||m.Tipo!="Entrada"||m.EsAjuste||DateOnly.FromDateTime(m.CreatedAtUtc.UtcDateTime.AddHours(-6))>p.FechaContable)throw new ArgumentException("La recepción debe ser normal, de esta empresa y no posterior a la fecha contable.");
 if(await db.LineasFacturaCompra.AnyAsync(x=>x.MovimientoId==id,ct))throw new InvalidOperationException("Una recepción ya fue facturada. Actualiza la lista.");
 if(await db.CorreccionesCostosInventario.AnyAsync(x=>x.MovimientoId==id,ct))throw new InvalidOperationException("La recepción tiene correcciones de costo; requiere conciliación específica antes de facturar.");
 var c=await db.CostosMovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.MovimientoId==id,ct);
 var link=await db.AsientosInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.DocumentoId==id&&x.Origen=="Movimiento",ct);
 if(c?.CostoDocumento==null||c.MonedaDocumento!=p.Moneda||c.TipoCambio!=p.TipoCambio||link?.AsientoId==null||link.ImporteContable<=0)throw new InvalidOperationException("Selecciona recepciones contabilizadas con importe positivo, misma moneda y tasa que la factura.");
 var asiento=await db.AsientosContables.AsNoTracking().SingleAsync(x=>x.Id==link.AsientoId,ct);
 if(asiento.Anulado||!await db.DetallesAsiento.AnyAsync(x=>x.AsientoContableId==asiento.Id&&x.CuentaContableId==cuentaPendiente&&x.Haber==link.ImporteContable&&x.Debe==0,ct))throw new InvalidOperationException("La recepción no tiene una contrapartida pendiente válida.");
 var articulo=await db.Articulos.Where(x=>x.Id==m.ArticuloId).Select(x=>x.Codigo+" · "+x.Nombre).SingleAsync(ct);
 var neto=R(m.Cantidad*c.CostoDocumento.Value);
 if(neto<=0||neto>9999999999999999.99m)throw new ArgumentException("Neto fuera del rango permitido.");
 lineas.Add(new(){EmpresaId=empresa,MovimientoId=id,MovimientoNumero=m.Numero,Articulo=articulo,Cantidad=m.Cantidad,Costo=c.CostoDocumento.Value,Neto=neto,ImportePendienteGtq=link.ImporteContable});
 }
 var netoDoc=lineas.Sum(x=>x.Neto);var iva=p.Tratamiento=="General"?R(netoDoc*0.12m):0;var total=netoDoc+iva;
 var netoGtq=lineas.Sum(x=>x.ImportePendienteGtq);var ivaGtq=R(iva*p.TipoCambio);var totalGtq=netoGtq+ivaGtq;
 if(new[]{netoDoc,iva,total,netoGtq,ivaGtq,totalGtq}.Any(x=>x>9999999999999999.99m))throw new ArgumentException("Importe fuera del rango contable.");
 if(R(netoDoc*p.TipoCambio)!=netoGtq||R(total*p.TipoCambio)!=totalGtq)throw new InvalidOperationException("La conversión no coincide a centavos con las recepciones. Requiere conciliación de redondeo; no se ajustará inventario silenciosamente.");
 var revision=Huella(new{hash,proveedor.Version,netoDoc,iva,total,netoGtq,ivaGtq,totalGtq,lineas=lineas.Select(x=>new{x.MovimientoId,x.Cantidad,x.Costo,x.ImportePendienteGtq})});
 if(!confirmar){await tx.CommitAsync(ct);return new{registrada=false,huella=revision,proveedor=proveedor.Nombre,neto=netoDoc,iva,total,netoGtq,ivaGtq,totalGtq,lineas,cuentas=cuentas.Select(x=>new{x.Id,x.Codigo,x.Nombre})};}
 if(p.HuellaEsperada!=revision)throw new InvalidOperationException("La vista previa cambió. Revisa nuevamente antes de confirmar.");
 if(p.ConEntradaMercancia){
 // Todas las entradas, sus asientos y la factura comparten esta transacción.
 for(var i=0;i<p.Entradas.Length;i++){
 var e=p.Entradas[i];
 await movimientos.AsegurarValoracionCompraAsync(empresa,usuario,e.ArticuloId,p.Referencia,ct);
 var m=await movimientos.RegistrarEnTransaccionAsync(empresa,usuario,new MovimientoInventarioRequest{SolicitudId=Guid.NewGuid(),Tipo="Entrada",ArticuloId=e.ArticuloId,BodegaDestinoId=e.BodegaId,Cantidad=e.Cantidad,Motivo="Factura de compra "+p.Referencia,Referencia=p.Referencia,Costo=new(e.Costo,p.Moneda,p.TipoCambio)},ct);
 var importe=await db.AsientosInventario.Where(x=>x.EmpresaId==empresa&&x.DocumentoId==m.Id&&x.Origen=="Movimiento").Select(x=>x.ImporteContable).SingleAsync(ct);
 if(importe!=lineas[i].ImportePendienteGtq)throw new InvalidOperationException("Cambió la valoración de la entrada. Revisa nuevamente.");
 lineas[i].MovimientoId=m.Id;lineas[i].MovimientoNumero=m.Numero;
 }
 }
 var actor=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
 var numero=await db.AsientosContables.Where(x=>x.EmpresaId==empresa).MaxAsync(x=>(int?)x.Numero,ct)??0;if(numero==int.MaxValue)throw new InvalidOperationException("Numeración agotada.");
 var a=new AsientoContable{EmpresaId=empresa,PeriodoContableId=periodos[0].Id,Numero=numero+1,Fecha=p.FechaContable,Concepto="Factura de compra "+p.Referencia,TipoDocumento="FacturaCompra",DocumentoReferencia=p.Referencia,CreatedBy=actor,Moneda=p.Moneda,TipoCambio=p.TipoCambio,FechaTipoCambio=null,FuenteTipoCambio="Tasas históricas de recepciones vinculadas"};db.AsientosContables.Add(a);
 db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=cuentaPendiente,Linea=1,Debe=netoGtq,DebeOriginal=netoDoc});
 if(iva>0)db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=p.CuentaIvaId!.Value,Linea=2,Debe=ivaGtq,DebeOriginal=iva});
 db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=p.CuentaProveedorId,Linea=3,Haber=totalGtq,HaberOriginal=total});
 var f=new FacturaCompra{EmpresaId=empresa,ProveedorId=p.ProveedorId,SolicitudId=p.SolicitudId,UsuarioId=usuario,Usuario=actor,ProveedorNombre=proveedor.Nombre,ProveedorIdentificacion=proveedor.Identificacion,Referencia=p.Referencia,Fecha=p.Fecha,FechaContable=p.FechaContable,ConEntradaMercancia=p.ConEntradaMercancia,EsFel=p.EsFel,AutorizacionFel=p.AutorizacionFel,SerieFel=p.SerieFel,NumeroFel=p.NumeroFel,TipoDte=p.TipoDte,Vencimiento=p.Vencimiento,Moneda=p.Moneda,TipoCambio=p.TipoCambio,Tratamiento=p.Tratamiento,MotivoFiscal=p.MotivoFiscal,CreditoFiscalConfirmado=p.CreditoFiscalConfirmado,Neto=netoDoc,Iva=iva,Total=total,NetoGtq=netoGtq,IvaGtq=ivaGtq,TotalGtq=totalGtq,CuentaProveedorId=p.CuentaProveedorId,CuentaIvaId=p.CuentaIvaId,AsientoId=a.Id,HuellaSolicitud=hash};
 db.FacturasCompra.Add(f);foreach(var l in lineas)l.FacturaId=f.Id;db.LineasFacturaCompra.AddRange(lineas);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{registrada=true,factura=f};
 }
 private async Task<List<LineaFacturaCompra>> PrepararEntradas(Guid empresa,FacturaCompraRequest p,decimal valorBase,CancellationToken ct){
 var lineas=new List<LineaFacturaCompra>();
 var acumuladas=new Dictionary<(Guid,Guid),decimal>();
 foreach(var e in p.Entradas){
 if(e==null||e.Cantidad<=0||e.Cantidad>999999999.9999m||decimal.Round(e.Cantidad,4)!=e.Cantidad)throw new ArgumentException("Cantidad positiva de hasta cuatro decimales requerida.");
 var costo=new CostoInventarioInput(e.Costo,p.Moneda,p.TipoCambio).EnQuetzales();
 if(e.Costo<=0)throw new ArgumentException("La factura requiere un costo neto positivo de hasta cuatro decimales.");
 var a=await db.Articulos.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==e.ArticuloId&&x.Activo,ct)??throw new ArgumentException("Selecciona un artículo activo de esta empresa.");
 var u=await db.UnidadesMedida.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==a.UnidadMedidaId&&x.Activo,ct);
 if(a.TipoProducto=="Servicio")throw new InvalidOperationException("La factura de compra de inventario requiere artículos físicos; no admite servicios.");
 if(u==null||!CatalogoInventarioService.TipoProductoValido(a.TipoProducto))throw new InvalidOperationException("Revisa el tipo de artículo y su unidad activa.");
 if(!u.PermiteDecimales&&decimal.Truncate(e.Cantidad)!=e.Cantidad)throw new ArgumentException("La unidad de medida no permite cantidades decimales.");
 if(!await db.Bodegas.AnyAsync(x=>x.EmpresaId==empresa&&x.Id==e.BodegaId&&x.Activo,ct))throw new ArgumentException("Selecciona una bodega activa de esta empresa.");
 var v=await db.ValoracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==e.ArticuloId,ct);
 var cantidad=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==e.ArticuloId).SumAsync(x=>(decimal?)x.Cantidad,ct)??0;
 if(v==null&&cantidad!=0)throw new InvalidOperationException("El artículo tiene existencias sin costo. Realiza primero la valoración de esas existencias.");
 if(cantidad!=(v?.CantidadValorada??0))throw new InvalidOperationException("Existencias y valoración no coinciden.");
 var clave=(e.ArticuloId,e.BodegaId);
 if(!acumuladas.TryGetValue(clave,out var saldo))saldo=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==e.ArticuloId&&x.BodegaId==e.BodegaId).Select(x=>(decimal?)x.Cantidad).SingleOrDefaultAsync(ct)??0;
 if(saldo+e.Cantidad>999999999.9999m)throw new ArgumentException("El saldo excedería el máximo permitido.");
 acumuladas[clave]=saldo+e.Cantidad;
 var nuevo=valorBase+decimal.Round(costo*e.Cantidad,8,MidpointRounding.AwayFromZero);
 var importe=R(nuevo)-R(valorBase);valorBase=nuevo;
 var neto=R(e.Cantidad*e.Costo);
 if(neto<=0||importe<=0)throw new ArgumentException("El importe de cada línea debe ser positivo al redondear a centavos.");
 lineas.Add(new(){EmpresaId=empresa,MovimientoId=Guid.Empty,Articulo=a.Codigo+" · "+a.Nombre,Cantidad=e.Cantidad,Costo=e.Costo,Neto=neto,ImportePendienteGtq=importe});
 }
 return lineas;
 }

 private static void ValidarFel(FacturaCompraRequest p){
 if(!p.EsFel){
 if(new[]{p.AutorizacionFel,p.SerieFel,p.NumeroFel,p.TipoDte}.Any(x=>!string.IsNullOrWhiteSpace(x)))throw new ArgumentException("Los datos FEL requieren seleccionar documento FEL.");
 p.AutorizacionFel=p.SerieFel=p.NumeroFel=p.TipoDte=null;return;
 }
 var uuid=(p.AutorizacionFel??"").Trim();
 p.AutorizacionFel=null;
 if(uuid.Length>0){
 if(!Guid.TryParseExact(uuid,"D",out var id)||id==Guid.Empty)throw new ArgumentException("El UUID opcional debe tener 36 caracteres con guiones.");
 p.AutorizacionFel=id.ToString("D").ToUpperInvariant();
 }
 p.SerieFel=(p.SerieFel??"").Trim().ToUpperInvariant();p.NumeroFel=(p.NumeroFel??"").Trim();p.TipoDte=(p.TipoDte??"").Trim().ToUpperInvariant();
 if(!System.Text.RegularExpressions.Regex.IsMatch(p.SerieFel,"^[A-Z0-9-]{1,20}$")||!System.Text.RegularExpressions.Regex.IsMatch(p.NumeroFel,"^[0-9]{1,20}$"))throw new ArgumentException("Ingresa serie y número FEL: serie hasta 20 caracteres y número hasta 20 dígitos.");
 p.NumeroFel=p.NumeroFel.TrimStart('0');if(p.NumeroFel.Length==0)p.NumeroFel="0";
 if(p.TipoDte is not ("FACT" or "FCAM" or "FPEQ" or "FCAP"))throw new ArgumentException("Este flujo admite facturas FACT, FCAM, FPEQ y FCAP. Otros DTE requieren su proceso específico.");
 if((p.TipoDte is "FPEQ" or "FCAP")!=(p.Tratamiento=="Pequeno"))throw new ArgumentException("El tipo de DTE y el tratamiento de pequeño contribuyente deben coincidir.");
 p.Referencia=p.SerieFel+"-"+p.NumeroFel;
 }

}
