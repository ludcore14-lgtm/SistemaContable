using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.System;
using SistemaContable.Api.Services;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController(ISystemStatusService systemStatusService) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<SystemStatusResponse>(StatusCodes.Status200OK)]
    public ActionResult<SystemStatusResponse> GetStatus() => Ok(systemStatusService.GetStatus());
}
