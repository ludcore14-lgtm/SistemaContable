using SistemaContable.Api.DTOs.Seguridad;

namespace SistemaContable.Api.Services.Seguridad;

public interface IRolService
{
    Task<IReadOnlyCollection<RolResponse>> ObtenerPorEmpresaAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default);

    Task<RolResponse?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid rolId,
        CancellationToken cancellationToken = default);

    Task<RolResponse?> CrearAsync(
        Guid empresaId,
        CrearRolRequest request,
        CancellationToken cancellationToken = default);

    Task<RolResponse?> ActualizarAsync(
        Guid empresaId,
        Guid rolId,
        ActualizarRolRequest request,
        CancellationToken cancellationToken = default);
}