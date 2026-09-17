namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class DetalleAsientoCrearDto
{
    public Guid CuentaContableId { get; set; }

    public string? Descripcion { get; set; }

    public decimal Debe { get; set; }

    public decimal Haber { get; set; }
}