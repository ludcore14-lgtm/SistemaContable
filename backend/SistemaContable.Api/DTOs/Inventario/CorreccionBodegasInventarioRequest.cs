namespace SistemaContable.Api.DTOs.Inventario;

public sealed class CorreccionBodegasInventarioRequest
{
    public Guid SolicitudId { get; set; }

    public Guid ArticuloId { get; set; }

    public Guid BodegaOrigenId { get; set; }

    public Guid BodegaDestinoId { get; set; }

    public decimal Cantidad { get; set; }

    public string Motivo { get; set; } = "";

    public string? Referencia { get; set; }
}