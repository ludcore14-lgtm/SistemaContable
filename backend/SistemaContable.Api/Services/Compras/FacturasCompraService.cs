using System.Data;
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
public sealed class FacturasCompraService(ApplicationDbContext db) {
 static DateOnly Hoy=>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
 static decimal R(decimal v)=>decimal.Round(v,2,MidpointRounding.AwayFromZero);
 static string Huella(object o)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o))));
 async Task Bloquear(Guid empresa,CancellationToken ct){var recurso="inventario-movimientos-"+empresa;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Compras ocupadas', 1;",ct);}
 public async Task<object> Opciones(Guid empresa,CancellationToken ct){
 var proveedores=await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activo).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.MonedaPreferida}).ToListAsync(ct);
 var cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activa&&!db.CuentasContables.Any(h=>h.CuentaPadreId==x.Id)&&(x.Tipo==TipoCuenta.Activo||x.Tipo==TipoCuenta.Pasivo)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Tipo}).ToListAsync(ct);
 return new{fecha=Hoy,proveedores,cuentas};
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
 return new{pagina,total=await q.CountAsync(ct),items=await q.OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip((pagina-1)*50).Take(50).ToListAsync(ct)};
 }
 public async Task<object> Detalle(Guid empresa,Guid id,CancellationToken ct){var f=await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new KeyNotFoundException("Factura no encontrada.");return new{factura=f,lineas=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.FacturaId==id).OrderBy(x=>x.MovimientoNumero).ToListAsync(ct)};}
 public async Task<object> Procesar(Guid empresa,Guid usuario,FacturaCompraRequest p,bool confirmar,CancellationToken ct){
 if(p.SolicitudId==Guid.Empty||p.Movimientos==null||p.Movimientos.Length is <1 or >50||p.Movimientos.Distinct().Count()!=p.Movimientos.Length)throw new ArgumentException("Selecciona de 1 a 50 recepciones distintas.");
 p.Referencia=(p.Referencia??"").Trim().ToUpperInvariant();p.MotivoFiscal=(p.MotivoFiscal??"").Trim();
 if(p.Referencia.Length is 0 or >100||p.MotivoFiscal.Length>300)throw new ArgumentException("Referencia obligatoria hasta 100 caracteres; motivo hasta 300.");
 if(p.Fecha==default||p.Fecha>Hoy||p.Vencimiento<p.Fecha)throw new ArgumentException("Revisa fecha y vencimiento. La fecha contable no puede ser futura.");
 if(p.Moneda is not ("GTQ" or "USD")||p.TipoCambio<=0||p.TipoCambio>9999.999999m||decimal.Round(p.TipoCambio,6)!=p.TipoCambio||p.Moneda=="GTQ"&&p.TipoCambio!=1)throw new ArgumentException("Moneda o tasa inválida (hasta seis decimales).");
 if(p.Tratamiento is not ("General" or "Pequeno" or "Exenta"))throw new ArgumentException("Selecciona el tratamiento fiscal.");
 if(p.Tratamiento=="General"&&!p.CreditoFiscalConfirmado)throw new ArgumentException("Confirma que el IVA documentado procede como crédito fiscal. Los casos no recuperables requieren un flujo específico.");
 if(p.Tratamiento!="General"&&(p.MotivoFiscal.Length==0||p.CuentaIvaId!=null||p.CreditoFiscalConfirmado))throw new ArgumentException("Pequeño contribuyente/exenta requiere referencia fiscal y no admite crédito de IVA.");
 var hash=Huella(new{empresa,usuario,p.SolicitudId,p.ProveedorId,p.Referencia,p.Fecha,p.Vencimiento,p.Moneda,p.TipoCambio,p.Tratamiento,p.MotivoFiscal,p.CreditoFiscalConfirmado,p.CuentaProveedorId,p.CuentaIvaId,movimientos=p.Movimientos.Order().ToArray()});
 await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await Bloquear(empresa,ct);
 var previa=await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.SolicitudId==p.SolicitudId,ct);
 if(previa!=null){if(previa.HuellaSolicitud!=hash)throw new InvalidOperationException("La solicitud ya fue usada con otros datos.");await tx.CommitAsync(ct);return new{registrada=true,factura=previa};}
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new InvalidOperationException("Empresa inactiva.");
 var proveedor=await db.Proveedores.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==p.ProveedorId&&x.Activo,ct)??throw new ArgumentException("Selecciona un proveedor activo de esta empresa.");
 if(await db.FacturasCompra.AnyAsync(x=>x.EmpresaId==empresa&&x.ProveedorId==p.ProveedorId&&x.Referencia==p.Referencia,ct))throw new InvalidOperationException("La referencia de factura ya está registrada para este proveedor.");
 var cfg=await db.IntegracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct)??throw new InvalidOperationException("Activa primero la integración contable de inventario.");
 var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=p.Fecha&&x.FechaFin>=p.Fecha).ToListAsync(ct);
 if(periodos.Count!=1)throw new InvalidOperationException("Debe existir un único período abierto para la fecha de factura.");
 if(p.CuentaProveedorId==cfg.EntradaGtqId||p.CuentaProveedorId==cfg.EntradaUsdId)throw new ArgumentException("La cuenta del proveedor no puede ser una cuenta de recepciones pendientes.");
 var cuentaPendiente=p.Moneda=="USD"?cfg.EntradaUsdId:cfg.EntradaGtqId;
 var ids=new List<Guid>{cuentaPendiente,p.CuentaProveedorId};if(p.Tratamiento=="General"){if(p.CuentaIvaId==null)throw new ArgumentException("Selecciona la cuenta de IVA crédito fiscal.");ids.Add(p.CuentaIvaId.Value);}
 var cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activa&&ids.Contains(x.Id)).ToListAsync(ct);
 if(ids.Distinct().Count()!=ids.Count||cuentas.Count!=ids.Count||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId!=null&&ids.Contains(x.CuentaPadreId.Value),ct)||cuentas.Single(x=>x.Id==p.CuentaProveedorId).Tipo!=TipoCuenta.Pasivo||p.CuentaIvaId!=null&&(p.CuentaIvaId==cfg.InventarioId||cuentas.Single(x=>x.Id==p.CuentaIvaId).Tipo!=TipoCuenta.Activo))throw new ArgumentException("Selecciona cuentas distintas, activas, de movimiento: proveedor de pasivo e IVA de activo.");
 var lineas=new List<LineaFacturaCompra>();
 foreach(var id in p.Movimientos.Order()){
 var m=await db.MovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct);
 if(m==null||m.Tipo!="Entrada"||m.EsAjuste||DateOnly.FromDateTime(m.CreatedAtUtc.UtcDateTime.AddHours(-6))>p.Fecha)throw new ArgumentException("La recepción debe ser normal, de esta empresa y no posterior a la factura.");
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
 var actor=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
 var numero=await db.AsientosContables.Where(x=>x.EmpresaId==empresa).MaxAsync(x=>(int?)x.Numero,ct)??0;if(numero==int.MaxValue)throw new InvalidOperationException("Numeración agotada.");
 var a=new AsientoContable{EmpresaId=empresa,PeriodoContableId=periodos[0].Id,Numero=numero+1,Fecha=p.Fecha,Concepto="Factura de compra "+p.Referencia,TipoDocumento="FacturaCompra",DocumentoReferencia=p.Referencia,CreatedBy=actor,Moneda=p.Moneda,TipoCambio=p.TipoCambio,FechaTipoCambio=null,FuenteTipoCambio="Tasas históricas de recepciones vinculadas"};db.AsientosContables.Add(a);
 db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=cuentaPendiente,Linea=1,Debe=netoGtq,DebeOriginal=netoDoc});
 if(iva>0)db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=p.CuentaIvaId!.Value,Linea=2,Debe=ivaGtq,DebeOriginal=iva});
 db.DetallesAsiento.Add(new(){AsientoContableId=a.Id,CuentaContableId=p.CuentaProveedorId,Linea=3,Haber=totalGtq,HaberOriginal=total});
 var f=new FacturaCompra{EmpresaId=empresa,ProveedorId=p.ProveedorId,SolicitudId=p.SolicitudId,UsuarioId=usuario,Usuario=actor,ProveedorNombre=proveedor.Nombre,ProveedorIdentificacion=proveedor.Identificacion,Referencia=p.Referencia,Fecha=p.Fecha,Vencimiento=p.Vencimiento,Moneda=p.Moneda,TipoCambio=p.TipoCambio,Tratamiento=p.Tratamiento,MotivoFiscal=p.MotivoFiscal,CreditoFiscalConfirmado=p.CreditoFiscalConfirmado,Neto=netoDoc,Iva=iva,Total=total,NetoGtq=netoGtq,IvaGtq=ivaGtq,TotalGtq=totalGtq,CuentaProveedorId=p.CuentaProveedorId,CuentaIvaId=p.CuentaIvaId,AsientoId=a.Id,HuellaSolicitud=hash};
 db.FacturasCompra.Add(f);foreach(var l in lineas)l.FacturaId=f.Id;db.LineasFacturaCompra.AddRange(lineas);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{registrada=true,factura=f};
 }
}

