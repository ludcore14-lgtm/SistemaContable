using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Inventario;

public sealed class CorreccionCostoService(ApplicationDbContext db, ContabilizacionInventarioService contabilidad)
{
    private static decimal R(decimal n) => decimal.Round(n, 8, MidpointRounding.AwayFromZero);
    public async Task<CorreccionCostoInventario> ProcesarAsync(Guid empresa, Guid usuario, CorreccionCostoRequest input, bool confirmar, CancellationToken ct)
    {
        if (input.SolicitudId == Guid.Empty || input.MovimientoId == Guid.Empty || input.Costo is null)
            throw new ArgumentException("Selecciona una entrada y un costo válido.");
        var costo = input.Costo.EnQuetzales();
        var motivo = input.Motivo?.Trim() ?? ""; var referencia = input.Referencia?.Trim() ?? "";
        if (motivo.Length is 0 or > 300 || referencia.Length > 100)
            throw new ArgumentException("Indica un motivo de hasta 300 caracteres y una referencia de hasta 100.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var recurso = "inventario-movimientos-" + empresa;
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Inventario ocupado', 1;", ct);
        var repetida = await db.CorreccionesCostosInventario.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresa && x.SolicitudId == input.SolicitudId, ct);
        if (repetida != null)
        {
            if (repetida.UsuarioId != usuario || repetida.MovimientoId != input.MovimientoId || repetida.CostoDocumento != input.Costo.CostoUnitario || repetida.MonedaDocumento != input.Costo.Moneda || repetida.TipoCambio != input.Costo.TipoCambio || repetida.Motivo != motivo || repetida.Referencia != referencia || confirmar && (repetida.CorreccionAnteriorId != input.CorreccionAnteriorId || repetida.CantidadValorada != input.CantidadEsperada || repetida.ValorAnterior != input.ValorEsperado))
                throw new InvalidOperationException("La solicitud ya fue utilizada con otros datos.");
            await tx.CommitAsync(ct); return repetida;
        }
        var m = await db.MovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x => x.Id == input.MovimientoId && x.EmpresaId == empresa, ct);
        if (m == null || m.Tipo != "Entrada") throw new ArgumentException("Solo se puede corregir el costo de una entrada de esta empresa.");
        if (!await db.Empresas.AnyAsync(x => x.Id == empresa && x.Activa, ct) || !await db.Articulos.AnyAsync(x => x.EmpresaId == empresa && x.Id == m.ArticuloId && x.Activo, ct))
            throw new InvalidOperationException("La empresa y el artículo deben estar activos.");
        if (await db.MovimientosInventario.AnyAsync(x => x.EmpresaId == empresa && x.ArticuloId == m.ArticuloId && x.Numero > m.Numero, ct))
            throw new InvalidOperationException("La entrada tiene movimientos posteriores del mismo artículo. Este caso requiere revisión de costos y no admite una corrección directa.");
        if(await db.LineasFacturaCompra.AnyAsync(x=>x.EmpresaId==empresa&&x.MovimientoId==m.Id,ct)) throw new InvalidOperationException("La recepción ya fue facturada. La corrección requiere un documento de compra compensatorio.");
        var original = await db.CostosMovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x => x.MovimientoId == m.Id, ct);
        if (original?.CostoEntrada == null) throw new InvalidOperationException("Esta entrada no tiene valoración registrada; no se pueden inventar costos anteriores.");
        var estado = await db.ValoracionesInventario.SingleAsync(x => x.Id == original.ValoracionId && x.EmpresaId == empresa && x.ArticuloId == m.ArticuloId, ct);
        var cantidad = await db.ExistenciasInventario.Where(x => x.EmpresaId == empresa && x.ArticuloId == m.ArticuloId).SumAsync(x => (decimal?)x.Cantidad, ct) ?? 0m;
        if (cantidad <= 0 || cantidad != estado.CantidadValorada || m.Cantidad > cantidad)
            throw new InvalidOperationException("La existencia y la cantidad valorada deben coincidir y conservar la entrada completa.");
        var anterior = await db.CorreccionesCostosInventario.AsNoTracking().Where(x => x.MovimientoId == m.Id).OrderByDescending(x => x.Numero).FirstOrDefaultAsync(ct);
        if (confirmar && (input.CantidadEsperada != cantidad || input.ValorEsperado != estado.ValorTotal || input.CorreccionAnteriorId != anterior?.Id))
            throw new InvalidOperationException("La valoración cambió desde la vista previa. Vuelve a revisar el efecto antes de confirmar.");
        var valorEntradaAnterior = anterior?.ValorEntradaNuevo ?? original.ValorMovimiento;
        decimal valorEntradaNuevo;
        try { valorEntradaNuevo = R(costo * m.Cantidad); }
        catch (OverflowException) { throw new ArgumentException("El importe excede el máximo permitido."); }
        var diferencia = valorEntradaNuevo - valorEntradaAnterior;
        var nuevo = estado.ValorTotal + diferencia;
        if (nuevo < 0 || nuevo >= 100000000000000000000m || valorEntradaNuevo >= 100000000000000000000m)
            throw new ArgumentException("El valor resultante está fuera del rango permitido.");
        if (diferencia == 0) throw new ArgumentException("El costo propuesto no cambia el valor de la entrada.");
        var actor = await db.Usuarios.AsNoTracking().SingleAsync(x => x.Id == usuario && x.Activo, ct);
        var correccion = new CorreccionCostoInventario {
            EmpresaId = empresa, SolicitudId = input.SolicitudId, MovimientoId = m.Id, MovimientoNumero = m.Numero, ValoracionId = estado.Id,
            CorreccionAnteriorId = anterior?.Id, CantidadEntrada = m.Cantidad, CantidadValorada = cantidad,
            CostoAnterior = anterior?.CostoNuevo ?? original.CostoEntrada.Value, CostoNuevo = costo,
            ValorEntradaAnterior = valorEntradaAnterior, ValorEntradaNuevo = valorEntradaNuevo, Diferencia = diferencia,
            ValorAnterior = estado.ValorTotal, ValorNuevo = nuevo, PromedioAnterior = R(estado.ValorTotal / cantidad), PromedioNuevo = R(nuevo / cantidad),
            MonedaDocumento = input.Costo.Moneda, CostoDocumento = input.Costo.CostoUnitario, TipoCambio = input.Costo.TipoCambio,
            Motivo = motivo, Referencia = referencia, UsuarioId = usuario, UsuarioNombre = actor.NombreUsuario
        };
        if (confirmar)
        {
            estado.ValorTotal = nuevo;
            db.CorreccionesCostosInventario.Add(correccion);
            await contabilidad.PrepararAsync(empresa,"Correccion",correccion.Id,diferencia,"Ajuste",input.Costo.Moneda,actor.NombreUsuario,ct);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return correccion;
    }
    public async Task<object> HistorialAsync(Guid empresa, Guid articulo, int pagina, CancellationToken ct)
    {
        if (pagina < 1 || pagina > 1000000) throw new ArgumentException("Página inválida.");
        if (!await db.Articulos.AnyAsync(x => x.Id == articulo && x.EmpresaId == empresa, ct)) throw new ArgumentException("Artículo inválido.");
        var query = from c in db.CorreccionesCostosInventario.AsNoTracking() join v in db.ValoracionesInventario on c.ValoracionId equals v.Id
                    where c.EmpresaId == empresa && v.ArticuloId == articulo select c;
        return new { total = await query.CountAsync(ct), pagina, items = await query.OrderByDescending(x => x.Numero).Skip((pagina - 1) * 50).Take(50).ToListAsync(ct) };
    }
}
