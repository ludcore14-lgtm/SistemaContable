using SistemaContable.Api.DTOs.Contabilidad;

namespace SistemaContable.Api.Services.Contabilidad;

public interface IAsientoContableService
{
    Task<IReadOnlyList<AsientoContableRespuestaDto>> ObtenerTodosAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default);

    Task<AsientoContableRespuestaDto?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid asientoId,
        CancellationToken cancellationToken = default);

    Task<AsientoContableRespuestaDto> CrearAsync(
        Guid empresaId,
        AsientoContableCrearDto dto,
        CancellationToken cancellationToken = default);

    Task<AsientoContableRespuestaDto?> ActualizarAsync(
        Guid empresaId,
        Guid asientoId,
        AsientoContableActualizarDto dto,
        CancellationToken cancellationToken = default);

    Task<AsientoContableRespuestaDto?> AnularAsync(
    Guid empresaId,
    Guid asientoId,
    AsientoContableAnularDto dto,
    CancellationToken cancellationToken = default);        
}