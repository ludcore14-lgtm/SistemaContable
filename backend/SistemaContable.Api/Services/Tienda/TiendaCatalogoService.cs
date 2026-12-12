using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Tienda;

public sealed record TiendaArticuloDto(Guid Id, string Codigo, string Nombre, string? ImagenDataUrl,
    decimal? PrecioVentaGTQ, decimal? PrecioVentaUSD, string? Unidad, string? Categoria,
    decimal? PrecioOriginalGTQ, decimal? PrecioOriginalUSD, decimal? PorcentajeOferta,
    string? NombreOferta, DateTimeOffset? OfertaHastaUtc);

public sealed class TiendaCatalogoService(ApplicationDbContext db)
{
    public async Task<List<TiendaArticuloDto>> Listar(Guid empresaId, CancellationToken ct)
    {
        var ahora = DateTimeOffset.UtcNow;
        var articulos = await db.Articulos.AsNoTracking()
            .Where(a => a.EmpresaId == empresaId && a.Activo && a.TiendaVisible && a.TipoProducto == "Venta" && (a.PrecioVentaGTQ > 0 || a.PrecioVentaUSD > 0))
            .OrderBy(a => a.Nombre)
            .Select(a => new { a.Id, a.TipoArticuloId, a.Codigo, a.Nombre, a.ImagenDataUrl, a.PrecioVentaGTQ, a.PrecioVentaUSD,
                Unidad = db.UnidadesMedida.Where(u => u.Id == a.UnidadMedidaId).Select(u => u.Nombre).FirstOrDefault(),
                Categoria = db.TiposArticulo.Where(t => t.Id == a.TipoArticuloId && t.EmpresaId == empresaId && t.Activo).Select(t => t.Nombre).FirstOrDefault() })
            .ToListAsync(ct);
        var ids = articulos.Select(a => a.Id).ToArray();
        var tipos = articulos.Where(a => a.TipoArticuloId.HasValue).Select(a => a.TipoArticuloId!.Value).Distinct().ToArray();
        var ofertas = await db.OfertasTienda.AsNoTracking().Where(o => o.EmpresaId == empresaId && o.Activa && o.DesdeUtc <= ahora && o.HastaUtc > ahora &&
            ((o.ArticuloId != null && ids.Contains(o.ArticuloId.Value)) || (o.TipoArticuloId != null && tipos.Contains(o.TipoArticuloId.Value))))
            .OrderBy(o => o.ArticuloId == null).ThenByDescending(o => o.PorcentajeDescuento).ToListAsync(ct);
        return articulos.Select(a =>
        {
            var oferta = ofertas.FirstOrDefault(o => o.ArticuloId == a.Id) ?? ofertas.FirstOrDefault(o => o.TipoArticuloId == a.TipoArticuloId);
            var factor = oferta == null ? 1m : 1m - oferta.PorcentajeDescuento / 100m;
            return new TiendaArticuloDto(a.Id, a.Codigo, a.Nombre, a.ImagenDataUrl,
                a.PrecioVentaGTQ is null ? null : Math.Round(a.PrecioVentaGTQ.Value * factor, 2, MidpointRounding.AwayFromZero),
                a.PrecioVentaUSD is null ? null : Math.Round(a.PrecioVentaUSD.Value * factor, 2, MidpointRounding.AwayFromZero),
                a.Unidad, a.Categoria, oferta == null ? null : a.PrecioVentaGTQ, oferta == null ? null : a.PrecioVentaUSD,
                oferta?.PorcentajeDescuento, oferta?.Nombre, oferta?.HastaUtc);
        }).ToList();
    }
}
