using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Services.Contabilidad;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class AsientosContablesController(
    IAsientoContableService asientoService) : ControllerBase
{
    [HttpGet("empresas/{empresaId:guid}/asientos-contables")]
    [ProducesResponseType<IReadOnlyList<AsientoContableRespuestaDto>>(
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AsientoContableRespuestaDto>>> ObtenerTodos(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var asientos = await asientoService.ObtenerTodosAsync(
            empresaId,
            cancellationToken);

        return Ok(asientos);
    }

    [HttpGet("empresas/{empresaId:guid}/asientos-contables/{id:guid}")]
    [ProducesResponseType<AsientoContableRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsientoContableRespuestaDto>> ObtenerPorId(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var asiento = await asientoService.ObtenerPorIdAsync(
            empresaId,
            id,
            cancellationToken);

        return asiento is null
            ? NotFound()
            : Ok(asiento);
    }

    [HttpPost("empresas/{empresaId:guid}/asientos-contables")]
    [ProducesResponseType<AsientoContableRespuestaDto>(
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AsientoContableRespuestaDto>> Crear(
        Guid empresaId,
        AsientoContableCrearDto dto,
        CancellationToken cancellationToken)
    {
        var asiento = await asientoService.CrearAsync(
            empresaId,
            dto,
            cancellationToken);

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new
            {
                empresaId = asiento.EmpresaId,
                id = asiento.Id
            },
            asiento);
    }

    [HttpPut("empresas/{empresaId:guid}/asientos-contables/{id:guid}")]
    [ProducesResponseType<AsientoContableRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AsientoContableRespuestaDto>> Actualizar(
        Guid empresaId,
        Guid id,
        AsientoContableActualizarDto dto,
        CancellationToken cancellationToken)
    {
        var asiento = await asientoService.ActualizarAsync(
            empresaId,
            id,
            dto,
            cancellationToken);

        return asiento is null
            ? NotFound()
            : Ok(asiento);
    }
    [HttpPatch("empresas/{empresaId:guid}/asientos-contables/{id:guid}/anular")]
[ProducesResponseType<AsientoContableRespuestaDto>(
    StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status409Conflict)]
public async Task<ActionResult<AsientoContableRespuestaDto>> Anular(
    Guid empresaId,
    Guid id,
    AsientoContableAnularDto dto,
    CancellationToken cancellationToken)
{
    var asiento = await asientoService.AnularAsync(
        empresaId,
        id,
        dto,
        cancellationToken);

    return asiento is null
        ? NotFound()
        : Ok(asiento);
}
}