using SistemaContable.Api.DTOs.System;

namespace SistemaContable.Api.Services;

public interface ISystemStatusService
{
    SystemStatusResponse GetStatus();
}
