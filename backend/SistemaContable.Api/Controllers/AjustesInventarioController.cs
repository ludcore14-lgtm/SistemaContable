using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Services.Inventario;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario-ajustes")]
public sealed class AjustesInventarioController(
    AjustesInventarioService service,
    MovimientosInventarioService consultas) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> Historial(Guid empresaId, Guid? articuloId, Guid? bodegaId, CancellationToken ct, int pagina = 1) =>
        Ejecutar(async () => Ok(await consultas.HistorialAsync(empresaId, articuloId, bodegaId, pagina, ct, soloAjustes: true)));

    [HttpGet("opciones")]
    public Task<IActionResult> Opciones(Guid empresaId, CancellationToken ct) =>
        Ejecutar(async () => Ok(await consultas.OpcionesAsync(empresaId, ct)));

    [HttpGet("existencias")]
    public Task<IActionResult> Existencias(Guid empresaId, Guid? articuloId, Guid? bodegaId, CancellationToken ct) =>
        Ejecutar(async () => Ok(await consultas.ExistenciasAsync(empresaId, articuloId, bodegaId, ct)));

    [HttpPost]
    public Task<IActionResult> Registrar(
        Guid empresaId,
        AjusteInventarioRequest input,
        CancellationToken ct) =>
        Ejecutar(async () =>
        {
            if (!Guid.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                    User.FindFirstValue("sub"),
                    out var usuarioId))
            {
                return Unauthorized();
            }

            return Ok(
                await service.RegistrarAsync(
                    empresaId,
                    usuarioId,
                    input,
                    ct));
        });

    [HttpPost("correccion-bodegas")]
    public Task<IActionResult> CorreccionBodegas(
        Guid empresaId,
        CorreccionBodegasInventarioRequest input,
        CancellationToken ct) =>
        Ejecutar(async () =>
        {
            if (!Guid.TryParse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                    User.FindFirstValue("sub"),
                    out var usuarioId))
            {
                return Unauthorized();
            }

            return Ok(
                await service.CorreccionEntreBodegasAsync(
                    empresaId,
                    usuarioId,
                    input,
                    ct));
        });

    private async Task<IActionResult> Ejecutar(
        Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (ArgumentException e)
        {
            return Problem(
                statusCode: 400,
                detail: e.Message);
        }
        catch (InvalidOperationException e)
        {
            return Problem(
                statusCode: 409,
                detail: e.Message);
        }
        catch (SqlException e) when (e.Number is 1205 or 51000)
        {
            return Problem(
                statusCode: 409,
                detail:
                    "Otro movimiento está en proceso. Vuelve a intentar con los mismos datos.");
        }
    }
}