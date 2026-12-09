namespace SistemaContable.Api.Models.Entities;

public sealed class Articulo : RegistroInventario
{
    public Guid? TipoArticuloId { get; set; }
    public decimal? PrecioVentaGTQ { get; set; }
    public decimal? PrecioVentaUSD { get; set; }
    public Guid UnidadMedidaId { get; set; }
    // Nulos únicamente para artículos anteriores pendientes de completar.
    public Guid? BodegaPredeterminadaId { get; set; }
    public string? TipoProducto { get; set; }
    public string ImagenDataUrl { get; set; } = "";
    public bool TiendaVisible { get; set; }
}
