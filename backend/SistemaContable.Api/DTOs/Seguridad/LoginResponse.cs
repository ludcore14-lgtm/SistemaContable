namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class LoginResponse
{
    public Guid UsuarioId { get; set; }

    public required string Nombre { get; set; }

    public string? Correo { get; set; }

    public string NombreUsuario { get; set; } = string.Empty;

    public bool EsPropietario { get; set; }
    public bool EsSuperUsuario { get; set; }

    public required string Token { get; set; }
    public Guid? EmpresaId { get; set; }
    public IReadOnlyCollection<string> Permisos { get; set; } = [];

    public required IReadOnlyCollection<EmpresaUsuarioResponse> Empresas { get; set; }
}
