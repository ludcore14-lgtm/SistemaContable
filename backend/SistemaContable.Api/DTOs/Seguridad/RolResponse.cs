namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class RolResponse
{
    public Guid Id { get; set; }

    public Guid EmpresaId { get; set; }

    public required string Nombre { get; set; }

    public string? Descripcion { get; set; }

    public bool Activo { get; set; }
}