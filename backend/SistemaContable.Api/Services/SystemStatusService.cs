using Microsoft.Extensions.Options;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.DTOs.System;

namespace SistemaContable.Api.Services;

public sealed class SystemStatusService(
    IOptions<ApplicationSettings> applicationSettings,
    IHostEnvironment environment) : ISystemStatusService
{
    public SystemStatusResponse GetStatus()
    {
        var settings = applicationSettings.Value;
        return new SystemStatusResponse(settings.Name, settings.Version, environment.EnvironmentName, DateTimeOffset.UtcNow);
    }
}
