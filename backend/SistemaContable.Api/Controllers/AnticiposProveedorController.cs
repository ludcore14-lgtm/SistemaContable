using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Compras;
using SistemaContable.Api.Services.Compras;
namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/anticipos-proveedor")]
public sealed class AnticiposProveedorController(AnticiposProveedorService service) : ControllerBase
{
    [HttpGet("opciones")] public Task<IActionResult> Opciones(Guid empresaId, CancellationToken ct) => Ejecutar(() => service.Opciones(empresaId, ct));
    [HttpGet] public Task<IActionResult> Historial(Guid empresaId, CancellationToken ct, int pagina = 1) => Ejecutar(() => service.Historial(empresaId, pagina, ct));
    [HttpPost("vista-previa")] public Task<IActionResult> VistaPrevia(Guid empresaId, AnticipoProveedorRequest p, CancellationToken ct) => Usuario(u => service.Registrar(empresaId, u, p, false, ct));
    [HttpPost] public Task<IActionResult> Registrar(Guid empresaId, AnticipoProveedorRequest p, CancellationToken ct) => Usuario(u => service.Registrar(empresaId, u, p, true, ct));
    [HttpPost("aplicaciones/vista-previa")] public Task<IActionResult> VistaPreviaAplicacion(Guid empresaId, AplicacionAnticipoRequest p, CancellationToken ct) => Usuario(u => service.Aplicar(empresaId, u, p, false, ct));
    [HttpPost("aplicaciones")] public Task<IActionResult> Aplicar(Guid empresaId, AplicacionAnticipoRequest p, CancellationToken ct) => Usuario(u => service.Aplicar(empresaId, u, p, true, ct));
    [HttpPost("reversiones/vista-previa")] public Task<IActionResult> VistaPreviaReversion(Guid empresaId, ReversionAnticipoRequest p, CancellationToken ct) => Usuario(u => service.Revertir(empresaId, u, p, false, ct));
    [HttpPost("reversiones")] public Task<IActionResult> Revertir(Guid empresaId, ReversionAnticipoRequest p, CancellationToken ct) => Usuario(u => service.Revertir(empresaId, u, p, true, ct));
    Task<IActionResult> Usuario(Func<Guid, Task<object>> f) => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var u) ? Ejecutar(() => f(u)) : Task.FromResult<IActionResult>(Unauthorized());
    async Task<IActionResult> Ejecutar(Func<Task<object>> f)
    {
        try { return Ok(await f()); }
        catch (ArgumentException e) { return Problem(statusCode: 400, detail: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, detail: e.Message); }
    }
}
