namespace SistemaContable.Api.Models.Entities;

public sealed class Empresa : AuditableEntity
{
    public required string Nombre { get; set; }
    public string? Nit { get; set; }
    public bool Activa { get; set; } = true;
}
