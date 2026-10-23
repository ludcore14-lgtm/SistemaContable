using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;

namespace SistemaContable.Api.Services.Inventario;

public sealed class KardexInventarioService(ApplicationDbContext db)
{
    public async Task<object> ConsultarAsync(Guid empresaId, Guid articuloId, Guid? bodegaId,
        DateOnly desde, DateOnly hasta, int pagina, CancellationToken ct, bool completo = false)
    {
        if (articuloId == Guid.Empty || bodegaId == Guid.Empty)
            throw new ArgumentException("Selecciona un artículo y una bodega válida.");
        if (desde == default || hasta == default || desde > hasta || hasta.Year >= 9999)
            throw new ArgumentException("Indica un rango de fechas válido.");
        if (pagina < 1 || pagina > 1000000) throw new ArgumentException("La página no es válida.");
        // Guatemala no utiliza horario de verano. Límites inclusivo/exclusivo del día local.
        var inicio = new DateTimeOffset(desde.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-6));
        var fin = new DateTimeOffset(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-6));
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var recurso = "inventario-movimientos-" + empresaId;
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Shared', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Inventario ocupado', 1;", ct);
        var articulo = await (from a in db.Articulos.AsNoTracking()
            join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id
            where a.EmpresaId == empresaId && a.Id == articuloId
            select new { a.Id, a.Codigo, a.Nombre, unidad = u.Nombre }).SingleOrDefaultAsync(ct)
            ?? throw new ArgumentException("El artículo no pertenece a esta empresa.");
        var bodegas = await db.Bodegas.AsNoTracking().Where(x => x.EmpresaId == empresaId)
            .ToDictionaryAsync(x => x.Id, x => x.Nombre, ct);
        if (bodegaId.HasValue && !bodegas.ContainsKey(bodegaId.Value))
            throw new ArgumentException("La bodega no pertenece a esta empresa.");
        var movimientos = await db.MovimientosInventario.AsNoTracking()
            .Where(x => x.EmpresaId == empresaId && x.ArticuloId == articuloId &&
                (!bodegaId.HasValue || x.BodegaOrigenId == bodegaId || x.BodegaDestinoId == bodegaId))
            .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Numero).ToListAsync(ct);
        var existenciaActual = await db.ExistenciasInventario.AsNoTracking()
            .Where(x => x.EmpresaId == empresaId && x.ArticuloId == articuloId && (!bodegaId.HasValue || x.BodegaId == bodegaId))
            .SumAsync(x => (decimal?)x.Cantidad, ct) ?? 0m;
        decimal saldo = 0, saldoInicial = 0, entradas = 0, salidas = 0;
        var items = new List<object>();
        var total = 0;
        foreach (var m in movimientos)
        {
            var entrada = m.BodegaDestinoId.HasValue && (!bodegaId.HasValue || m.BodegaDestinoId == bodegaId) ? m.Cantidad : 0m;
            var salida = m.BodegaOrigenId.HasValue && (!bodegaId.HasValue || m.BodegaOrigenId == bodegaId) ? m.Cantidad : 0m;
            saldo += entrada - salida;
            if (m.CreatedAtUtc < inicio) { saldoInicial = saldo; continue; }
            if (m.CreatedAtUtc >= fin) continue;
            entradas += entrada; salidas += salida;
            if (completo || (total >= (pagina - 1) * 50 && items.Count < 50))
                items.Add(new { m.Id, m.Numero, fecha = m.CreatedAtUtc, m.Tipo, m.EsAjuste,
                    origen = m.BodegaOrigenId.HasValue ? bodegas.GetValueOrDefault(m.BodegaOrigenId.Value) : null,
                    destino = m.BodegaDestinoId.HasValue ? bodegas.GetValueOrDefault(m.BodegaDestinoId.Value) : null,
                    entrada, salida, saldo, m.Motivo, m.Referencia, usuario = m.UsuarioNombre });
            total++;
        }
        await tx.CommitAsync(ct);
        return new { articulo, bodega = bodegaId.HasValue ? bodegas[bodegaId.Value] : "Todas las bodegas",
            desde, hasta, zonaHoraria = "America/Guatemala", saldoInicial, entradas, salidas,
            saldoFinal = saldoInicial + entradas - salidas, saldoSegunHistorial = saldo,
            existenciaActual, diferencia = existenciaActual - saldo, conciliado = existenciaActual == saldo,
            total, pagina, tamanoPagina = 50, items };
    }
}
