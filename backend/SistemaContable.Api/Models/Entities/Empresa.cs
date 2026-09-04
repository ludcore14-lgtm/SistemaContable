namespace SistemaContable.Api.Models.Entities;

// Entidad inicial de multiempresa. Aún no se persiste: la conexión a SQL Server
// y el DbContext se incorporarán en el siguiente paso.
public sealed class Empresa : AuditableEntity
{
    public required string Nombre { get; set; }
    public string? Nit { get; set; }
    public bool Activa { get; set; } = true;
}
