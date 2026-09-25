namespace SistemaContable.Api.Models.Entities;

public sealed class DetalleAsiento
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid AsientoContableId { get; set; }

    public Guid CuentaContableId { get; set; }

    public int Linea { get; set; }

    public string? Descripcion { get; set; }

    public decimal DebeOriginal { get; set; }
    public decimal HaberOriginal { get; set; }

    public decimal Debe { get; set; }

    public decimal Haber { get; set; }
}