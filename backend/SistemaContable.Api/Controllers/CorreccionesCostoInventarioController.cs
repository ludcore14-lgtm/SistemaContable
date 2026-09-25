using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;
[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario-valoracion/correcciones")]
public sealed class CorreccionesCostoInventarioController(CorreccionCostoService service) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> Historial(Guid empresaId, Guid articuloId, CancellationToken ct, int pagina = 1) => Ejecutar(async () => Ok(await service.HistorialAsync(empresaId, articuloId, pagina, ct)));
    [HttpPost("vista-previa")]
    public Task<IActionResult> VistaPrevia(Guid empresaId, CorreccionCostoRequest input, CancellationToken ct) => Procesar(empresaId, input, false, ct);
    [HttpPost]
    public Task<IActionResult> Registrar(Guid empresaId, CorreccionCostoRequest input, CancellationToken ct) => Procesar(empresaId, input, true, ct);
    private Task<IActionResult> Procesar(Guid empresa, CorreccionCostoRequest input, bool confirmar, CancellationToken ct) => Ejecutar(async () => {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var usuario)) return Unauthorized();
        return Ok(await service.ProcesarAsync(empresa, usuario, input, confirmar, ct));
    });
    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (ArgumentException e) { return Problem(statusCode: 400, detail: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, detail: e.Message); }
        catch (SqlException e) when (e.Number is 1205 or 51000) { return Problem(statusCode: 409, detail: "Inventario ocupado. Reintenta con los mismos datos."); }
    }
}
