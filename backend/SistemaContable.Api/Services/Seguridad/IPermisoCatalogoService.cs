namespace SistemaContable.Api.Services.Seguridad;

public interface IPermisoCatalogoService
{
    Task SincronizarAsync(
        CancellationToken cancellationToken = default);
}