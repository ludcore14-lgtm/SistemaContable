namespace SistemaContable.Api.DTOs.Inventario;

public sealed class AjusteInventarioRequest
{
    public CostoInventarioInput? Costo { get; set; }
    public Guid SolicitudId { get; set; }

    public Guid ArticuloId { get; set; }

    public Guid BodegaId { get; set; }

    public decimal CantidadNueva { get; set; }

    public string Motivo { get; set; } = "";

    public string? Referencia { get; set; }
}