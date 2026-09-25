namespace SistemaContable.Api.DTOs.Seguridad;

public sealed class SeleccionarEmpresaResponse
{
    public Guid EmpresaId { get; set; }

    public required string EmpresaNombre { get; set; }

    public required string Token { get; set; }

    public required IReadOnlyCollection<string> Roles { get; set; }

    public required IReadOnlyCollection<string> Permisos { get; set; }
}