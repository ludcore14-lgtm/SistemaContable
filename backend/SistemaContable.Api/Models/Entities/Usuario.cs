namespace SistemaContable.Api.Models.Entities;

public sealed class Usuario : AuditableEntity
{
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

    public bool EsSuperUsuario { get; set; } = false;
}
