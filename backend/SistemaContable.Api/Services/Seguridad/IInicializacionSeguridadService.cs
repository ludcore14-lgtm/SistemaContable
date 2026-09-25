using SistemaContable.Api.DTOs.Seguridad;

namespace SistemaContable.Api.Services.Seguridad;

public interface IInicializacionSeguridadService
{
    Task<bool> CrearAdministradorInicialAsync(
        CrearAdministradorInicialRequest request,
        CancellationToken cancellationToken = default);
}