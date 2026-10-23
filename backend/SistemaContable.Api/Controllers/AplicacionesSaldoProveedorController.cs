using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Compras;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/aplicaciones-saldo-proveedor")]
public sealed class AplicacionesSaldoProveedorController(
    AplicacionesSaldoProveedorService service) : ControllerBase
{
    
    [HttpGet("opciones")]
    public async Task<IActionResult> Opciones(
        Guid empresaId,
        [FromQuery] Guid proveedorId,
        [FromQuery] string moneda = "GTQ",
        CancellationToken ct = default)
    {
        try
        {
            return Ok(
                await service.Opciones(
                    empresaId,
                    proveedorId,
                    moneda,
                    ct));
        }
        catch (ArgumentException ex)
        {
            return Problem(
                statusCode: 400,
                detail: ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                statusCode: 404,
                detail: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                statusCode: 409,
                detail: ex.Message);
        }
    }
    
    [HttpPost("vista-previa")]
    public Task<IActionResult> VistaPrevia(
        Guid empresaId,
        AplicacionSaldoProveedorRequest input,
        CancellationToken ct)
        => Procesar(empresaId, input, false, ct);

    [HttpPost]
    public Task<IActionResult> Registrar(
        Guid empresaId,
        AplicacionSaldoProveedorRequest input,
        CancellationToken ct)
        => Procesar(empresaId, input, true, ct);

    private Task<IActionResult> Procesar(
        Guid empresaId,
        AplicacionSaldoProveedorRequest input,
        bool confirmar,
        CancellationToken ct)
    {
        if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub"),
                out var usuarioId))
        {
            return Task.FromResult<IActionResult>(Unauthorized());
        }

        return Ejecutar(() =>
            service.Procesar(
                empresaId,
                usuarioId,
                input,
                confirmar,
                ct));
    }

    private async Task<IActionResult> Ejecutar(
        Func<Task<object>> accion)
    {
        try
        {
            return Ok(await accion());
        }
        catch (ArgumentException ex)
        {
            return Problem(
                statusCode: 400,
                detail: ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                statusCode: 404,
                detail: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                statusCode: 409,
                detail: ex.Message);
        }
    }
}