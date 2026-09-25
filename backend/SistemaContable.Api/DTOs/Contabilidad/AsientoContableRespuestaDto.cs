namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class AsientoContableRespuestaDto
{
    public Guid Id { get; set; }

    public Guid EmpresaId { get; set; }

    public string Moneda { get; set; } = "GTQ";
    public decimal TipoCambio { get; set; } = 1m;
    public DateOnly? FechaTipoCambio { get; set; }
    public string FuenteTipoCambio { get; set; } = "Manual";

    public Guid PeriodoContableId { get; set; }

    public DateOnly Fecha { get; set; }

    public int Numero { get; set; }

    public string Concepto { get; set; } = string.Empty;

    public string? TipoDocumento { get; set; }

    public string? DocumentoReferencia { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public List<DetalleAsientoRespuestaDto> Detalles { get; set; } = [];

    public bool Anulado { get; set; }

    public DateTimeOffset? FechaAnulacionUtc { get; set; }

    public string? AnuladoPor { get; set; }

    public string? MotivoAnulacion { get; set; }
}