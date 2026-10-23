using System.Text.Json.Serialization;
namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class CuentaBancariaRequest
{
    public Guid SolicitudId { get; set; }
    public Guid CuentaContableId { get; set; }
    public string Banco { get; set; } = "";
    public string Alias { get; set; } = "";
    public string? HuellaEsperada { get; set; }
}
public sealed class MovimientoExtractoRequest
{
    public Guid Id { get; set; }
    public DateOnly Fecha { get; set; }
    public string Referencia { get; set; } = "";
    public string Concepto { get; set; } = "";
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Importe { get; set; }
}
public sealed class CoincidenciaRequest
{
    public Guid[] Banco { get; set; } = [];
    public Guid[] Libro { get; set; } = [];
}
public sealed class DocumentoConciliacionRequest
{
    public Guid[] LibroSaldoInicial { get; set; } = [];
    public MovimientoExtractoRequest[] Movimientos { get; set; } = [];
    public CoincidenciaRequest[] Coincidencias { get; set; } = [];
    public Dictionary<Guid,string> MotivosPendientes { get; set; } = [];
}
public sealed class ConciliacionRequest
{
    public Guid SolicitudId { get; set; }
    public Guid? Id { get; set; }
    public Guid CuentaBancariaId { get; set; }
    public int VersionEsperada { get; set; }
    public string Accion { get; set; } = "Guardar";
    public string Motivo { get; set; } = "";
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal SaldoInicial { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal SaldoFinal { get; set; }
    public DocumentoConciliacionRequest Documento { get; set; } = new();
    public string? HuellaEsperada { get; set; }
}
