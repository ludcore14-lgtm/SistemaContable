namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class ActualizarRolRequest
{
    public required string Nombre { get; set; }

    public string? Descripcion { get; set; }
}