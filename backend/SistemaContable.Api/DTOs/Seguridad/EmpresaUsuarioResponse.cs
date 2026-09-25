namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class EmpresaUsuarioResponse
{
    public Guid Id { get; set; }

    public required string Nombre { get; set; }
}