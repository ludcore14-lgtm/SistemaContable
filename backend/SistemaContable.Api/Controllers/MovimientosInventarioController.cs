using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Services.Inventario;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario-movimientos")]
public sealed class MovimientosInventarioController(MovimientosInventarioService service, KardexInventarioService kardex) : ControllerBase
{
    [HttpGet("kardex")]
    public Task<IActionResult> Kardex(Guid empresaId, Guid articuloId, Guid? bodegaId, DateOnly desde, DateOnly hasta, CancellationToken ct, int pagina = 1) =>
        Ejecutar(async () => Ok(await kardex.ConsultarAsync(empresaId, articuloId, bodegaId, desde, hasta, pagina, ct)));

    [HttpGet("opciones")]
    public async Task<IActionResult> Opciones(Guid empresaId, CancellationToken ct) => Ok(await service.OpcionesAsync(empresaId, ct));

    [HttpGet("existencias")]
    public async Task<IActionResult> Existencias(Guid empresaId, Guid? articuloId, Guid? bodegaId, CancellationToken ct) => Ok(await service.ExistenciasAsync(empresaId, articuloId, bodegaId, ct));

    [HttpGet]
    public Task<IActionResult> Historial(Guid empresaId, Guid? articuloId, Guid? bodegaId, CancellationToken ct, int pagina = 1) =>
        Ejecutar(async () => Ok(await service.HistorialAsync(empresaId, articuloId, bodegaId, pagina, ct)));

    [HttpPost]
    public Task<IActionResult> Registrar(Guid empresaId, MovimientoInventarioRequest input, CancellationToken ct) => Ejecutar(async () =>
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var usuarioId)) return Unauthorized();
        return Ok(await service.RegistrarAsync(empresaId, usuarioId, input, ct));
    });

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (ArgumentException e) { return Problem(statusCode: 400, detail: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, detail: e.Message); }
        catch (SqlException e) when (e.Number is 1205 or 51000)
        { return Problem(statusCode: 409, detail: "Otro movimiento está en proceso. Vuelve a intentar con los mismos datos."); }
    }
}
