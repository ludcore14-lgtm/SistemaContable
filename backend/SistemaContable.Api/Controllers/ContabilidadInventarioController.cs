using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;
[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario-contabilidad")]
public sealed class ContabilidadInventarioController(ContabilizacionInventarioService service):ControllerBase
{
    [HttpGet] public async Task<IActionResult> Consultar(Guid empresaId,CancellationToken ct)=>Ok(await service.ConsultarAsync(empresaId,ct));
    [HttpPost("activar")] public async Task<IActionResult> Activar(Guid empresaId,ActivarContabilidadInventarioRequest input,CancellationToken ct) {
        if(!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var usuario)) return Unauthorized();
        return Ok(await service.ActivarAsync(empresaId,usuario,input,ct));
    }
}
