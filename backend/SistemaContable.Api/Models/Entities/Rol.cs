namespace SistemaContable.Api.Models.Entities;

public sealed class Rol : AuditableEntity
{
    public Guid EmpresaId { get; set; }

    public required string Nombre { get; set; }

    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;
}