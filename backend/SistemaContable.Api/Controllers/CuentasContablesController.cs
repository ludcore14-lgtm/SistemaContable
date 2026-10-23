using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Services.Contabilidad;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api")]
public sealed partial class CuentasContablesController(
    ICuentaContableService cuentaService, SistemaContable.Api.Data.ApplicationDbContext db) : ControllerBase
{
    [HttpGet("empresas/{empresaId:guid}/cuentas-contables")]
    [ProducesResponseType<IReadOnlyList<CuentaContableRespuestaDto>>(
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CuentaContableRespuestaDto>>> ObtenerPorEmpresa(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var cuentas = await cuentaService.ObtenerPorEmpresaAsync(
            empresaId,
            cancellationToken);

        return Ok(cuentas);
    }

    [HttpGet("empresas/{empresaId:guid}/cuentas-contables/jerarquico")]
    [ProducesResponseType<IReadOnlyList<CuentaContableJerarquicaRespuestaDto>>(
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CuentaContableJerarquicaRespuestaDto>>> ObtenerJerarquico(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var cuentas = await cuentaService.ObtenerJerarquicoPorEmpresaAsync(
            empresaId,
            cancellationToken);

        return Ok(cuentas);
    }

    [HttpGet("empresas/{empresaId:guid}/cuentas-contables/{id:guid}")]
    [ProducesResponseType<CuentaContableRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]

    public async Task<ActionResult<CuentaContableRespuestaDto>> ObtenerPorId(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var cuenta = await cuentaService.ObtenerPorIdAsync(
            empresaId,
            id,
            cancellationToken);

        return cuenta is null
            ? NotFound()
            : Ok(cuenta);
    }

    [HttpPost("empresas/{empresaId:guid}/cuentas-contables")]
    [ProducesResponseType<CuentaContableRespuestaDto>(
        StatusCodes.Status201Created)]
    public async Task<ActionResult<CuentaContableRespuestaDto>> Crear(
        Guid empresaId,
        CuentaContableCrearDto dto,
        CancellationToken cancellationToken)
    {
        // El EmpresaId utilizado por el servicio proviene de la ruta.
        // Esto evita que el cliente pueda crear una cuenta en otra empresa
        // enviando un EmpresaId diferente dentro del JSON.
        dto.EmpresaId = empresaId;

        var cuenta = await cuentaService.CrearAsync(
            dto,
            cancellationToken);

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new
            {
                empresaId = cuenta.EmpresaId,
                id = cuenta.Id
            },
            cuenta);
    }

    [HttpPut("empresas/{empresaId:guid}/cuentas-contables/{id:guid}")]
    [ProducesResponseType<CuentaContableRespuestaDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentaContableRespuestaDto>> Actualizar(
        Guid empresaId,
        Guid id,
        CuentaContableActualizarDto dto,
        CancellationToken cancellationToken)
    {
        var cuenta = await cuentaService.ActualizarAsync(
            empresaId,
            id,
            dto,
            cancellationToken);

        return cuenta is null
            ? NotFound()
            : Ok(cuenta);
    }

    [HttpDelete("empresas/{empresaId:guid}/cuentas-contables/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var desactivada = await cuentaService.DesactivarAsync(
            empresaId,
            id,
            cancellationToken);

        return desactivada
            ? NoContent()
            : NotFound();
    }
}
