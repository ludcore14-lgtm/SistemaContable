using System.Text.Json.Serialization;
namespace SistemaContable.Api.DTOs.Inventario;

public sealed class CorreccionCostoRequest
{
    public Guid SolicitudId { get; set; }
    public Guid MovimientoId { get; set; }
    public CostoInventarioInput? Costo { get; set; }
    public string Motivo { get; set; } = "";
    public string Referencia { get; set; } = "";
    public Guid? CorreccionAnteriorId { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal? CantidadEsperada { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal? ValorEsperado { get; set; }
}
