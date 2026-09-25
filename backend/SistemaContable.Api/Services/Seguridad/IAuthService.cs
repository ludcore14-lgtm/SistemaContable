using SistemaContable.Api.DTOs.Seguridad;

namespace SistemaContable.Api.Services.Seguridad;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<SeleccionarEmpresaResponse?> SeleccionarEmpresaAsync(
        Guid usuarioId,
        SeleccionarEmpresaRequest request,
        CancellationToken cancellationToken = default);
}