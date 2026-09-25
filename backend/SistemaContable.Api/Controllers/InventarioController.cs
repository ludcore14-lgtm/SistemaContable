using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Services.Inventario;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario/{tipo}")]
public sealed class InventarioController(CatalogoInventarioService service) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> Listar(Guid empresaId, string tipo, CancellationToken ct) =>
        Ejecutar(tipo, async () => Ok(await service.ListarAsync(empresaId, tipo, ct)));

    [HttpPost]
    public Task<IActionResult> Crear(Guid empresaId, string tipo, CatalogoInventarioRequest input, CancellationToken ct) =>
        Ejecutar(tipo, async () => {
            var row = await service.GuardarAsync(empresaId, tipo, null, input, ct);
            return StatusCode(StatusCodes.Status201Created, row);
        });

    [HttpPut("{id:guid}")]
    public Task<IActionResult> Actualizar(Guid empresaId, string tipo, Guid id, CatalogoInventarioRequest input, CancellationToken ct) =>
        Ejecutar(tipo, async () => Ok(await service.GuardarAsync(empresaId, tipo, id, input, ct)));

    [HttpPatch("{id:guid}/activar")]
    public Task<IActionResult> Activar(Guid empresaId, string tipo, Guid id, CancellationToken ct) =>
        Ejecutar(tipo, async () => Ok(await service.EstadoAsync(empresaId, tipo, id, true, ct)));

    [HttpPatch("{id:guid}/desactivar")]
    public Task<IActionResult> Desactivar(Guid empresaId, string tipo, Guid id, CancellationToken ct) =>
        Ejecutar(tipo, async () => Ok(await service.EstadoAsync(empresaId, tipo, id, false, ct)));

    // Solo expone mensajes previstos de este módulo, también en producción.
    private async Task<IActionResult> Ejecutar(string tipo, Func<Task<IActionResult>> action)
    {
        if (!CatalogoInventarioService.TipoValido(tipo)) return NotFound();
        try { return await action(); }
        catch (KeyNotFoundException e) { return Problem(statusCode: 404, detail: e.Message); }
        catch (ArgumentException e) { return Problem(statusCode: 400, detail: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, detail: e.Message); }
    }
}
