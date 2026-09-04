using SistemaContable.Api.Services;

namespace SistemaContable.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<ISystemStatusService, SystemStatusService>();
        return services;
    }
}
