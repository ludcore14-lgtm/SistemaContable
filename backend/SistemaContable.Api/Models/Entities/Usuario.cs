namespace SistemaContable.Api.Models.Entities;

public sealed class Usuario : AuditableEntity
{
    // Null is reserved for bootstrap administration or legacy accounts without a company.
    public Guid? EmpresaId { get; set; }

    public required string Nombre { get; set; }

    public string? Correo { get; set; }

    public string NombreUsuario { get; set; } = string.Empty;

    public string Apellidos { get; set; } = string.Empty;
    public string? Area { get; set; }
    public int IntentosFallidos { get; set; }
    public bool Bloqueado { get; set; }
    public DateTimeOffset? BloqueadoHastaUtc { get; set; }

    public required string PasswordHash { get; set; }

    public bool Activo { get; set; } = true;

    public TipoAccesoUsuario TipoAcceso { get; set; } = TipoAccesoUsuario.Operador;

    public bool EsPropietario { get; set; } = false;
    public bool EsSuperUsuario { get; set; } = false;
}
