namespace SistemaContable.Api.Models.Entities;

public sealed class OfertaTienda : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid? ArticuloId { get; set; }
    public Guid? TipoArticuloId { get; set; }
    public string Nombre { get; set; } = "";
    public decimal PorcentajeDescuento { get; set; }
    public DateTimeOffset DesdeUtc { get; set; }
    public DateTimeOffset HastaUtc { get; set; }
    public bool Activa { get; set; } = true;
    public Guid Version { get; set; } = Guid.NewGuid();
}
