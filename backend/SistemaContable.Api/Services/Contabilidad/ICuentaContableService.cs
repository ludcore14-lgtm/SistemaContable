using SistemaContable.Api.DTOs.Contabilidad;

namespace SistemaContable.Api.Services.Contabilidad;

public interface ICuentaContableService
{
    Task<IReadOnlyList<CuentaContableRespuestaDto>> ObtenerPorEmpresaAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default);

    Task<CuentaContableRespuestaDto?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CuentaContableJerarquicaRespuestaDto>>
        ObtenerJerarquicoPorEmpresaAsync(
            Guid empresaId,
            CancellationToken cancellationToken = default);

    Task<CuentaContableRespuestaDto> CrearAsync(
        CuentaContableCrearDto dto,
        CancellationToken cancellationToken = default);

    Task<CuentaContableRespuestaDto?> ActualizarAsync(
        Guid empresaId,
        Guid id,
        CuentaContableActualizarDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DesactivarAsync(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken = default);
}