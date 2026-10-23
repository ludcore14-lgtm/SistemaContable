using System.Text.Json.Serialization;
namespace SistemaContable.Api.DTOs.Compras;

public sealed class AnticipoProveedorRequest
{
    public Guid SolicitudId { get; set; }
    public Guid ProveedorId { get; set; }
    public Guid CuentaAnticipoId { get; set; }
    public Guid CuentaSalidaId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Moneda { get; set; } = "GTQ";
    public string Referencia { get; set; } = "";
    public string Metodo { get; set; } = "Transferencia";
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Importe { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal TipoCambio { get; set; } = 1;
    public string? HuellaEsperada { get; set; }
}
public sealed class AplicacionAnticipoRequest
{
    public Guid SolicitudId { get; set; }
    public Guid AnticipoId { get; set; }
    public Guid FacturaId { get; set; }
    public DateOnly Fecha { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Importe { get; set; }
    public string? HuellaEsperada { get; set; }
}
public sealed class ReversionAnticipoRequest
{
    public Guid SolicitudId { get; set; }
    public Guid? AnticipoId { get; set; }
    public Guid? AplicacionId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Motivo { get; set; } = "";
    public string? HuellaEsperada { get; set; }
}
