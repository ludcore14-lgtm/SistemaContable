namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class AsientoContableCrearDto
{
    public Guid PeriodoContableId { get; set; }

    public DateOnly Fecha { get; set; }

    public int Numero { get; set; }

    public string Concepto { get; set; } = string.Empty;

    public string? TipoDocumento { get; set; }

    public string? DocumentoReferencia { get; set; }

    public string? CreatedBy { get; set; }

    public List<DetalleAsientoCrearDto> Detalles { get; set; } = [];
}