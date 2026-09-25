namespace SistemaContable.Api.Models.Entities;

public sealed class Articulo : RegistroInventario
{
    public Guid UnidadMedidaId { get; set; }
    // Nulos únicamente para artículos anteriores pendientes de completar.
    public Guid? BodegaPredeterminadaId { get; set; }
    public string? TipoProducto { get; set; }
}
