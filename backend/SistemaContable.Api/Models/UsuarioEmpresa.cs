namespace SistemaContable.Api.Models.Entities;

public sealed class UsuarioEmpresa : AuditableEntity
{
    public Guid UsuarioId { get; set; }

    public Guid EmpresaId { get; set; }

    public Guid? JefeUsuarioId { get; set; }

    public Guid? BodegaPosId { get; set; }

    public bool Activo { get; set; } = true;
}
