using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Services.Contabilidad;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class PeriodosContablesController(
    IPeriodoContableService periodoService) : ControllerBase
{
    [HttpGet("empresas/{empresaId:guid}/periodos-contables")]
    [ProducesResponseType<IReadOnlyList<PeriodoContableRespuestaDto>>(
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PeriodoContableRespuestaDto>>> ObtenerTodos(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var periodos = await periodoService.ObtenerTodosAsync(
            empresaId,
            cancellationToken);

        return Ok(periodos);
    }

    [HttpGet("empresas/{empresaId:guid}/periodos-contables/{id:guid}")]
    [ProducesResponseType<PeriodoContableRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PeriodoContableRespuestaDto>> ObtenerPorId(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var periodo = await periodoService.ObtenerPorIdAsync(
            empresaId,
            id,
            cancellationToken);

        return periodo is null
            ? NotFound()
            : Ok(periodo);
    }

    [HttpPost("empresas/{empresaId:guid}/periodos-contables")]
    [ProducesResponseType<PeriodoContableRespuestaDto>(
        StatusCodes.Status201Created)]
    public async Task<ActionResult<PeriodoContableRespuestaDto>> Crear(
        Guid empresaId,
        PeriodoContableCrearDto dto,
        CancellationToken cancellationToken)
    {
        var periodo = await periodoService.CrearAsync(
            empresaId,
            dto,
            cancellationToken);

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new
            {
                empresaId = periodo.EmpresaId,
                id = periodo.Id
            },
            periodo);
    }

    [HttpPut("empresas/{empresaId:guid}/periodos-contables/{id:guid}")]
    [ProducesResponseType<PeriodoContableRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PeriodoContableRespuestaDto>> Actualizar(
        Guid empresaId,
        Guid id,
        PeriodoContableActualizarDto dto,
        CancellationToken cancellationToken)
    {
        var periodo = await periodoService.ActualizarAsync(
            empresaId,
            id,
            dto,
            cancellationToken);

        return periodo is null
            ? NotFound()
            : Ok(periodo);
    }

    [HttpPatch("empresas/{empresaId:guid}/periodos-contables/{id:guid}/cerrar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cerrar(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var cerrado = await periodoService.CerrarAsync(
            empresaId,
            id,
            cancellationToken);

        return cerrado
            ? NoContent()
            : NotFound();
    }

    [HttpPatch("empresas/{empresaId:guid}/periodos-contables/{id:guid}/reabrir")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reabrir(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var reabierto = await periodoService.ReabrirAsync(
            empresaId,
            id,
            cancellationToken);

        return reabierto
            ? NoContent()
            : NotFound();
    }
}