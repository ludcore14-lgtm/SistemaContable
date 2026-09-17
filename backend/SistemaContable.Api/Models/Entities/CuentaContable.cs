namespace SistemaContable.Api.Models.Entities;

public sealed class CuentaContable : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid? CuentaPadreId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public TipoCuenta Tipo { get; set; }
    public bool Activa { get; set; } = true;
}
