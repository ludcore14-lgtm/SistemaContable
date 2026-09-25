using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;
[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario-valoracion")]
public sealed class ValoracionInventarioController(ValoracionInventarioService service, MovimientosInventarioService consultas) : ControllerBase
{
    [HttpGet("opciones")]
    public Task<IActionResult> Opciones(Guid empresaId, CancellationToken ct) => Ejecutar(async () => Ok(await consultas.OpcionesAsync(empresaId, ct)));
    [HttpGet]
    public Task<IActionResult> Consultar(Guid empresaId, Guid articuloId, CancellationToken ct, int pagina = 1) => Ejecutar(async () => Ok(await service.ConsultarAsync(empresaId, articuloId, pagina, ct)));
    [HttpPost("apertura")]
    public Task<IActionResult> Abrir(Guid empresaId, AperturaValoracionRequest input, CancellationToken ct) => Ejecutar(async () => {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var usuario)) return Unauthorized();
        return Ok(await service.AbrirAsync(empresaId, usuario, input, ct));
    });
    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (ArgumentException e) { return Problem(statusCode: 400, detail: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, detail: e.Message); }
        catch (SqlException e) when (e.Number is 1205 or 51000) { return Problem(statusCode: 409, detail: "Inventario ocupado. Reintenta con los mismos datos."); }
    }
}
