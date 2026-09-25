namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class AsientoContableCrearDto
{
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

    public List<DetalleAsientoCrearDto> Detalles { get; set; } = [];
}