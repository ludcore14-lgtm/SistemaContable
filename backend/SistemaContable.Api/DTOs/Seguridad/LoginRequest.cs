namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class LoginRequest
{
    public string? Correo { get; set; }

    public string? NombreUsuario { get; set; }
    public Guid? EmpresaId { get; set; }
    public string? CodigoInstitucion { get; set; }

    public required string Password { get; set; }
}
