using SistemaContable.Api.DTOs.Contabilidad;

namespace SistemaContable.Api.Services.Contabilidad;

public interface IPeriodoContableService
{
    Task<IReadOnlyList<PeriodoContableRespuestaDto>> ObtenerTodosAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default);

    Task<PeriodoContableRespuestaDto?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid periodoId,
        CancellationToken cancellationToken = default);

    Task<PeriodoContableRespuestaDto> CrearAsync(
        Guid empresaId,
        PeriodoContableCrearDto dto,
        CancellationToken cancellationToken = default);

    Task<PeriodoContableRespuestaDto?> ActualizarAsync(
        Guid empresaId,
        Guid periodoId,
        PeriodoContableActualizarDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> CerrarAsync(
        Guid empresaId,
        Guid periodoId,
        CancellationToken cancellationToken = default);

    Task<bool> ReabrirAsync(
        Guid empresaId,
        Guid periodoId,
        CancellationToken cancellationToken = default);
}