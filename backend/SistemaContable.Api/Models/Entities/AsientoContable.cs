namespace SistemaContable.Api.Models.Entities;

public sealed class AsientoContable : AuditableEntity
{
    public Guid EmpresaId { get; set; }

    public string Moneda { get; set; } = "GTQ";
    public decimal TipoCambio { get; set; } = 1m;
    public DateOnly? FechaTipoCambio { get; set; }
    public string FuenteTipoCambio { get; set; } = "Manual";

    public Guid PeriodoContableId { get; set; }

    public DateOnly Fecha { get; set; }

    public int Numero { get; set; }

    public required string Concepto { get; set; }

    public string? TipoDocumento { get; set; }

    public string? DocumentoReferencia { get; set; }

    public string? CreatedBy { get; set; }

    public bool Anulado { get; set; } = false;

    public DateTimeOffset? FechaAnulacionUtc { get; set; }

    public string? AnuladoPor { get; set; }

    public string? MotivoAnulacion { get; set; }
}