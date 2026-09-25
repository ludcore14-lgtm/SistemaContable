namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class DetalleAsientoRespuestaDto
{
    public Guid Id { get; set; }

    public Guid AsientoContableId { get; set; }

    public Guid CuentaContableId { get; set; }

    public int Linea { get; set; }

    public string? Descripcion { get; set; }

    public decimal DebeOriginal { get; set; }
    public decimal HaberOriginal { get; set; }

    public decimal Debe { get; set; }

    public decimal Haber { get; set; }
}