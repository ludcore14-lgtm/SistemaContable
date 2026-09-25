using System.Data;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Inventario;

public sealed class ActivarContabilidadInventarioRequest
{
    public Guid SolicitudId { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal ValorEsperado { get; set; }
}
public sealed class ContabilizacionInventarioService(ApplicationDbContext db)
{
    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
    private static decimal R(decimal v) => decimal.Round(v,2,MidpointRounding.AwayFromZero);
    private static readonly string[] Codigos = ["1.1.4.1","2.3.1","2.3.2","5.1","4.2","6.1","3.1"];
    private async Task Bloquear(Guid empresa,CancellationToken ct) {
        var recurso="inventario-movimientos-"+empresa;
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Inventario ocupado', 1;",ct);
    }
    public async Task<object> ConsultarAsync(Guid empresa,CancellationToken ct) {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct); await Bloquear(empresa,ct);
        var c=await db.IntegracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct);
        var valor=await db.ValoracionesInventario.Where(x=>x.EmpresaId==empresa).SumAsync(x=>(decimal?)x.ValorTotal,ct)??0;
        var cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa && Codigos.Contains(x.Codigo)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Activa}).ToListAsync(ct);
        var saldo=c==null?0:await (from d in db.DetallesAsiento join a in db.AsientosContables on d.AsientoContableId equals a.Id where a.EmpresaId==empresa && !a.Anulado && d.CuentaContableId==c.InventarioId select (decimal?)(d.Debe-d.Haber)).SumAsync(ct)??0;
        var links=await db.AsientosInventario.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderByDescending(x=>x.CreatedAtUtc).Take(50).Select(x=>new{x.Origen,x.DocumentoId,x.AsientoId,x.ImporteContable,x.VariacionValor,x.CreatedAtUtc}).ToListAsync(ct);
        await tx.CommitAsync(ct);
        return new { activa=c!=null,fecha=Hoy,configuracion=c,valorInventario=valor,valorContable=saldo,diferencia=R(valor)-saldo,cuentas,ultimosDocumentos=links };
    }
    public async Task<IntegracionInventario> ActivarAsync(Guid empresa,Guid usuario,ActivarContabilidadInventarioRequest input,CancellationToken ct) {
        if(input.SolicitudId==Guid.Empty) throw new ArgumentException("Solicitud inválida.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct); await Bloquear(empresa,ct);
        var previa=await db.IntegracionesInventario.SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct);
        if(previa!=null) {
            if(previa.SolicitudId!=input.SolicitudId || previa.ValorApertura!=input.ValorEsperado) throw new InvalidOperationException("La integración ya está activa.");
            await tx.CommitAsync(ct); return previa;
        }
        if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct)) throw new InvalidOperationException("Empresa inactiva.");
        var stocks=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa).GroupBy(x=>x.ArticuloId).Select(g=>new{Id=g.Key,Cantidad=g.Sum(x=>x.Cantidad)}).ToListAsync(ct);
        var valores=await db.ValoracionesInventario.Where(x=>x.EmpresaId==empresa).ToListAsync(ct);
        if(stocks.Any(s=>s.Cantidad!=0 && !valores.Any(v=>v.ArticuloId==s.Id&&v.CantidadValorada==s.Cantidad)) || valores.Any(v=>v.CantidadValorada!=(stocks.SingleOrDefault(s=>s.Id==v.ArticuloId)?.Cantidad??0)))
            throw new InvalidOperationException("Todos los artículos con existencias deben tener valoración y estar conciliados.");
        var valor=valores.Sum(v=>v.ValorTotal);
        if(valor!=input.ValorEsperado) throw new InvalidOperationException("El valor de inventario cambió. Actualiza y vuelve a revisar la apertura.");
        var cuentas=await db.CuentasContables.Where(x=>x.EmpresaId==empresa&&Codigos.Contains(x.Codigo)&&x.Activa).ToListAsync(ct);
        if(cuentas.Count!=Codigos.Length) throw new InvalidOperationException("Faltan cuentas activas del catálogo de integración. Revisa las cuentas mostradas.");
        var ids=cuentas.Select(c=>c.Id).ToList();
        if(await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId!=null&&ids.Contains(x.CuentaPadreId.Value),ct)) throw new InvalidOperationException("Las cuentas de integración deben ser de movimiento.");
        var tipos=new[]{TipoCuenta.Activo,TipoCuenta.Pasivo,TipoCuenta.Pasivo,TipoCuenta.Costo,TipoCuenta.Ingreso,TipoCuenta.Gasto,TipoCuenta.Patrimonio};
        for(var i=0;i<Codigos.Length;i++) if(cuentas.Single(x=>x.Codigo==Codigos[i]).Tipo!=tipos[i]) throw new InvalidOperationException("El tipo contable de una cuenta de integración no corresponde a su uso.");
        Guid Cuenta(string codigo)=>cuentas.Single(x=>x.Codigo==codigo).Id;
        var cuentaInventario=Cuenta("1.1.4.1");
        if(await db.DetallesAsiento.AnyAsync(x=>x.CuentaContableId==cuentaInventario,ct)) throw new InvalidOperationException("La cuenta de inventario ya tiene asientos. Requiere conciliación previa; no se duplicará la apertura.");
        var nombre=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
        var c=new IntegracionInventario{EmpresaId=empresa,SolicitudId=input.SolicitudId,FechaInicio=Hoy,InventarioId=cuentaInventario,EntradaGtqId=Cuenta("2.3.1"),EntradaUsdId=Cuenta("2.3.2"),SalidaId=Cuenta("5.1"),PositivoId=Cuenta("4.2"),NegativoId=Cuenta("6.1"),AperturaId=Cuenta("3.1"),ValorApertura=valor,ValorBase=0,Usuario=nombre};
        db.IntegracionesInventario.Add(c);
        await PrepararConConfiguracion(c,"Inicio",c.Id,valor,c.AperturaId,nombre,ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return c;
    }
    public Task<bool> ActivaAsync(Guid empresa,CancellationToken ct)=>db.IntegracionesInventario.AnyAsync(x=>x.EmpresaId==empresa,ct);
    // Se agrega al mismo DbContext y transacción del documento; no guarda por separado.
    public async Task PrepararAsync(Guid empresa,string origen,Guid documento,decimal delta,string operacion,string? moneda,string usuario,CancellationToken ct) {
        var c=await db.IntegracionesInventario.SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct); if(c==null) return;
        var contra=operacion switch {"Entrada"=>moneda=="USD"?c.EntradaUsdId:c.EntradaGtqId,"Salida"=>c.SalidaId,"Apertura"=>c.AperturaId,_=>delta>=0?c.PositivoId:c.NegativoId};
        await PrepararConConfiguracion(c,origen,documento,delta,contra,usuario,ct);
    }
    private async Task PrepararConConfiguracion(IntegracionInventario c,string origen,Guid documento,decimal delta,Guid contra,string usuario,CancellationToken ct) {
        if(await db.AsientosInventario.AnyAsync(x=>x.EmpresaId==c.EmpresaId&&x.Origen==origen&&x.DocumentoId==documento,ct)) throw new InvalidOperationException("Documento ya contabilizado.");
        var nuevo=c.ValorBase+delta;
        var importe=R(nuevo)-R(c.ValorBase);
        if(nuevo<0 || Math.Abs(importe)>9999999999999999.99m) throw new InvalidOperationException("Importe fuera del rango contable.");
        var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==c.EmpresaId&&!x.Cerrado&&x.FechaInicio<=Hoy&&x.FechaFin>=Hoy).ToListAsync(ct);
        if(periodos.Count!=1) throw new InvalidOperationException("Debe existir un único período abierto para la fecha actual de Guatemala.");
        var cuentas=await db.CuentasContables.Where(x=>x.EmpresaId==c.EmpresaId&&x.Activa&&(x.Id==c.InventarioId||x.Id==contra)).ToListAsync(ct);
        if(cuentas.Count!=2 || await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId==c.InventarioId||x.CuentaPadreId==contra,ct)) throw new InvalidOperationException("Las cuentas de contabilización deben seguir activas y ser de movimiento.");
        var link=new AsientoInventario{EmpresaId=c.EmpresaId,Origen=origen,DocumentoId=documento,VariacionValor=delta,ImporteContable=importe,ValorBaseFinal=nuevo};
        if(importe!=0) {
            var max=await db.AsientosContables.Where(x=>x.EmpresaId==c.EmpresaId).MaxAsync(x=>(int?)x.Numero,ct)??0;
            if(max==int.MaxValue) throw new InvalidOperationException("Se agotó la numeración de asientos.");
            var a=new AsientoContable{EmpresaId=c.EmpresaId,PeriodoContableId=periodos[0].Id,Fecha=Hoy,Numero=max+1,Concepto=$"Inventario: {origen} {documento}",TipoDocumento="Inventario",DocumentoReferencia=documento.ToString(),CreatedBy=usuario,Moneda="GTQ",TipoCambio=1,FechaTipoCambio=Hoy,FuenteTipoCambio="Valoración histórica del documento"};
            db.AsientosContables.Add(a); var n=Math.Abs(importe);
            db.DetallesAsiento.AddRange(new DetalleAsiento{AsientoContableId=a.Id,CuentaContableId=c.InventarioId,Linea=1,Debe=importe>0?n:0,Haber=importe<0?n:0,DebeOriginal=importe>0?n:0,HaberOriginal=importe<0?n:0},new DetalleAsiento{AsientoContableId=a.Id,CuentaContableId=contra,Linea=2,Debe=importe<0?n:0,Haber=importe>0?n:0,DebeOriginal=importe<0?n:0,HaberOriginal=importe>0?n:0});
            link.AsientoId=a.Id;
        }
        c.ValorBase=nuevo; db.AsientosInventario.Add(link);
    }
}
