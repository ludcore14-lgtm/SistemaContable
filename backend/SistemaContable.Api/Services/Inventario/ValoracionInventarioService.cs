using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Inventario;

public sealed class ValoracionInventarioService(ApplicationDbContext db, ContabilizacionInventarioService contabilidad)
{
    private static decimal Redondear(decimal n) => decimal.Round(n, 8, MidpointRounding.AwayFromZero);
    private async Task Bloquear(Guid empresa, CancellationToken ct)
    {
        var recurso = "inventario-movimientos-" + empresa;
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Inventario ocupado', 1;", ct);
    }
    public async Task<ValoracionInventario> AbrirAsync(Guid empresa, Guid usuario, AperturaValoracionRequest input, CancellationToken ct)
    {
        if (input.SolicitudId == Guid.Empty || input.ArticuloId == Guid.Empty || input.Costo is null)
            throw new ArgumentException("Selecciona artículo, costo y solicitud válidos.");
        var costo = input.Costo.EnQuetzales();
        var motivo = input.Motivo?.Trim() ?? ""; var referencia = input.Referencia?.Trim() ?? "";
        if (motivo.Length is 0 or > 300 || referencia.Length > 100 || input.CantidadEsperada < 0)
            throw new ArgumentException("Indica existencia esperada, motivo y referencia válidos.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Bloquear(empresa, ct);
        var previo = await db.ValoracionesInventario.SingleOrDefaultAsync(x => x.EmpresaId == empresa && x.SolicitudId == input.SolicitudId, ct);
        if (previo != null)
        {
            if (previo.ArticuloId != input.ArticuloId || previo.UsuarioId != usuario || previo.CantidadApertura != input.CantidadEsperada || previo.CostoDocumento != input.Costo.CostoUnitario || previo.MonedaDocumento != input.Costo.Moneda || previo.TipoCambio != input.Costo.TipoCambio || previo.Motivo != motivo || previo.Referencia != referencia)
                throw new InvalidOperationException("La solicitud ya fue utilizada con otros datos.");
            await tx.CommitAsync(ct); return previo;
        }
        if (!await db.Empresas.AnyAsync(x => x.Id == empresa && x.Activa, ct) || !await db.Articulos.AnyAsync(x => x.Id == input.ArticuloId && x.EmpresaId == empresa && x.Activo, ct))
            throw new InvalidOperationException("La empresa y el artículo deben estar activos.");
        var actor = await db.Usuarios.SingleAsync(x => x.Id == usuario && x.Activo, ct);
        if (await db.ValoracionesInventario.AnyAsync(x => x.EmpresaId == empresa && x.ArticuloId == input.ArticuloId, ct))
            throw new InvalidOperationException("El artículo ya tiene una apertura de valoración.");
        var cantidad = await db.ExistenciasInventario.Where(x => x.EmpresaId == empresa && x.ArticuloId == input.ArticuloId).SumAsync(x => (decimal?)x.Cantidad, ct) ?? 0m;
        if (cantidad != input.CantidadEsperada) throw new InvalidOperationException("La existencia cambió. Actualiza y revisa la apertura antes de confirmar.");
        var apertura = new ValoracionInventario { EmpresaId = empresa, ArticuloId = input.ArticuloId, SolicitudId = input.SolicitudId,
            Moneda = "GTQ", CantidadApertura = cantidad, CostoApertura = costo, CantidadValorada = cantidad, ValorTotal = Redondear(cantidad * costo),
            MonedaDocumento = input.Costo.Moneda, CostoDocumento = input.Costo.CostoUnitario, TipoCambio = input.Costo.TipoCambio,
            UsuarioId = usuario, UsuarioNombre = actor.NombreUsuario, Motivo = motivo, Referencia = referencia };
        db.ValoracionesInventario.Add(apertura);
        await contabilidad.PrepararAsync(empresa,"AperturaArticulo",apertura.Id,apertura.ValorTotal,"Apertura",input.Costo.Moneda,actor.NombreUsuario,ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return apertura;
    }
    // Se ejecuta dentro de la transacción y bloqueo del movimiento físico, antes de SaveChanges.
    public async Task AplicarAsync(MovimientoInventario m, CostoInventarioInput? input, CancellationToken ct)
    {
        var estado = await db.ValoracionesInventario.SingleOrDefaultAsync(x => x.EmpresaId == m.EmpresaId && x.ArticuloId == m.ArticuloId, ct);
        if (estado == null)
        {
            if (input != null || await contabilidad.ActivaAsync(m.EmpresaId,ct)) throw new InvalidOperationException("Realiza primero la apertura de valoración del artículo.");
            return;
        }
        var cantidad = await db.ExistenciasInventario.Where(x => x.EmpresaId == m.EmpresaId && x.ArticuloId == m.ArticuloId).SumAsync(x => (decimal?)x.Cantidad, ct) ?? 0m;
        if (cantidad != estado.CantidadValorada) throw new InvalidOperationException("Existencias y valoración no coinciden. Revisa el historial antes de continuar.");
        if (m.Tipo != "Entrada" && input != null) throw new ArgumentException("Las salidas y traslados utilizan el promedio vigente; no admiten costo manual.");
        decimal costo, valor;
        if (m.Tipo == "Entrada")
        {
            if (input == null) throw new ArgumentException("El artículo está valorado. Indica el costo de la entrada y su moneda.");
            costo = input.EnQuetzales(); valor = Redondear(costo * m.Cantidad);
            estado.CantidadValorada += m.Cantidad; estado.ValorTotal += valor;
        }
        else
        {
            if (cantidad <= 0 || m.Cantidad > cantidad) throw new InvalidOperationException("Cantidad insuficiente para valorar la operación.");
            costo = Redondear(estado.ValorTotal / cantidad);
            valor = m.Cantidad == cantidad ? estado.ValorTotal : Redondear(estado.ValorTotal * (m.Cantidad / cantidad));
            if (m.Tipo == "Salida") { estado.CantidadValorada -= m.Cantidad; estado.ValorTotal -= valor; }
        }
        db.CostosMovimientosInventario.Add(new CostoMovimientoInventario { MovimientoId = m.Id, ValoracionId = estado.Id,
            CostoEntrada = input?.EnQuetzales(), CostoDocumento = input?.CostoUnitario, MonedaDocumento = input?.Moneda, TipoCambio = input?.TipoCambio,
            CostoAplicado = costo, ValorMovimiento = valor, CantidadFinal = estado.CantidadValorada, ValorFinal = estado.ValorTotal });
        if(m.Tipo != "Traslado") await contabilidad.PrepararAsync(m.EmpresaId,"Movimiento",m.Id,m.Tipo=="Entrada"?valor:-valor,m.EsAjuste?"Ajuste":m.Tipo,input?.Moneda,m.UsuarioNombre,ct);
    }
    public async Task ValidarReintentoAsync(Guid movimiento, CostoInventarioInput? costo, CancellationToken ct)
    {
        var previo = await db.CostosMovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x => x.MovimientoId == movimiento, ct);
        if (previo?.CostoDocumento != costo?.CostoUnitario || previo?.MonedaDocumento != costo?.Moneda || previo?.TipoCambio != costo?.TipoCambio)
            throw new InvalidOperationException("La solicitud ya fue utilizada con otro costo o tipo de cambio.");
    }
    public async Task<object> ConsultarAsync(Guid empresa, Guid articulo, int pagina, CancellationToken ct)
    {
        if (pagina < 1 || pagina > 1000000) throw new ArgumentException("Página inválida.");
        if (!await db.Articulos.AnyAsync(x => x.Id == articulo && x.EmpresaId == empresa, ct)) throw new ArgumentException("Artículo inválido.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Bloquear(empresa, ct);
        var estado = await db.ValoracionesInventario.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresa && x.ArticuloId == articulo, ct);
        var cantidad = await db.ExistenciasInventario.Where(x => x.EmpresaId == empresa && x.ArticuloId == articulo).SumAsync(x => (decimal?)x.Cantidad, ct) ?? 0m;
        var ultimo = await db.MovimientosInventario.Where(x => x.EmpresaId == empresa && x.ArticuloId == articulo).MaxAsync(x => (long?)x.Numero, ct);
        var query = from c in db.CostosMovimientosInventario.AsNoTracking() join m in db.MovimientosInventario on c.MovimientoId equals m.Id
            where m.EmpresaId == empresa && m.ArticuloId == articulo
            select new { m.Id, puedeCorregir = m.Tipo == "Entrada" && m.Numero == ultimo, m.Numero, fecha = m.CreatedAtUtc, m.Tipo, m.EsAjuste, m.Cantidad, c.CostoAplicado, c.ValorMovimiento, c.CantidadFinal, c.ValorFinal, c.CostoDocumento, c.MonedaDocumento, c.TipoCambio, m.Motivo, m.Referencia, usuario = m.UsuarioNombre };
        var total = await query.CountAsync(ct); var items = await query.OrderByDescending(x => x.Numero).Skip((pagina - 1) * 50).Take(50).ToListAsync(ct);
        var descuentos = await (from l in db.LineasNotaCreditoCompra.AsNoTracking() join n in db.NotasCreditoCompra on l.NotaId equals n.Id join lf in db.LineasFacturaCompra on l.LineaFacturaId equals lf.Id join m in db.MovimientosInventario on lf.MovimientoId equals m.Id join a in db.AsientosContables on n.AsientoId equals a.Id where n.EmpresaId==empresa&&m.ArticuloId==articulo&&n.Tratamiento=="Descuento" orderby n.CreatedAtUtc descending,l.Id select new{l.Id,n.Fecha,n.Serie,n.Numero,n.Motivo,n.Usuario,l.ReduccionInventarioGtq,l.ValorAnterior,l.ValorNuevo,l.CantidadValorada,asientoNumero=a.Numero}).Skip((pagina-1)*50).Take(50).ToListAsync(ct);
        var totalDescuentos=await (from l in db.LineasNotaCreditoCompra join n in db.NotasCreditoCompra on l.NotaId equals n.Id join lf in db.LineasFacturaCompra on l.LineaFacturaId equals lf.Id join m in db.MovimientosInventario on lf.MovimientoId equals m.Id where n.EmpresaId==empresa&&m.ArticuloId==articulo&&n.Tratamiento=="Descuento" select l.Id).CountAsync(ct);
        await tx.CommitAsync(ct);
        return new { descuentos,totalDescuentos,estado, cantidad, costoPromedio = estado == null ? (decimal?)null : estado.CantidadValorada == 0 ? 0 : Redondear(estado.ValorTotal / estado.CantidadValorada), conciliado = estado != null && cantidad == estado.CantidadValorada, pagina, total, tamanoPagina = 50, items };
    }
}
