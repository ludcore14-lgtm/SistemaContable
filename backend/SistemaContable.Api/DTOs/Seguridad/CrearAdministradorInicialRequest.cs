namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class CrearAdministradorInicialRequest
{
    public required string Nombre { get; set; }

    public required string Correo { get; set; }

    public required string Password { get; set; }

    public Guid EmpresaId { get; set; }
}