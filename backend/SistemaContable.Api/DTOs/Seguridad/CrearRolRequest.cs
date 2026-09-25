namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class CrearRolRequest
{
    public required string Nombre { get; set; }

    public string? Descripcion { get; set; }
}