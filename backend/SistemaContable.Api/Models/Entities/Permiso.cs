namespace SistemaContable.Api.Models.Entities;

public sealed class Permiso : AuditableEntity
{
    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    public required string Modulo { get; set; }

    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;
}