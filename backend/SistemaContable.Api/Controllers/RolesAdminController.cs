using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Seguridad;
using SistemaContable.Api.Services.Seguridad;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/admin/empresas/{empresaId:guid}/roles")]
[Authorize(Policy = "SuperUsuario")]
public sealed class RolesAdminController : ControllerBase
{
    private readonly IRolService _rolService;

    public RolesAdminController(IRolService rolService)
    {
        _rolService = rolService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<RolResponse>>> ObtenerPorEmpresa(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        if (empresaId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "La empresa no es válida."
            });
        }

        var roles = await _rolService.ObtenerPorEmpresaAsync(
            empresaId,
            cancellationToken);

        return Ok(roles);
    }

    [HttpGet("{rolId:guid}")]
    public async Task<ActionResult<RolResponse>> ObtenerPorId(
        Guid empresaId,
        Guid rolId,
        CancellationToken cancellationToken)
    {
        if (empresaId == Guid.Empty || rolId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "La empresa y el rol deben ser válidos."
            });
        }

        var rol = await _rolService.ObtenerPorIdAsync(
            empresaId,
            rolId,
            cancellationToken);

        if (rol is null)
        {
            return NotFound(new
            {
                message = "No se encontró el rol para la empresa indicada."
            });
        }

        return Ok(rol);
    }


    [HttpPost]
    public async Task<ActionResult<RolResponse>> Crear(
        Guid empresaId,
        [FromBody] CrearRolRequest request,
        CancellationToken cancellationToken)
    {
        if (empresaId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "La empresa no es válida."
            });
        }

        if (string.IsNullOrWhiteSpace(request.Nombre))
        {
            return BadRequest(new
            {
                message = "El nombre del rol es obligatorio."
            });
        }

        var rol = await _rolService.CrearAsync(
            empresaId,
            request,
            cancellationToken);

        if (rol is null)
        {
            return Conflict(new
            {
                message = "No fue posible crear el rol. Verifique que la empresa exista y que no exista otro rol con el mismo nombre."
            });
        }

        return CreatedAtAction(
            nameof(ObtenerPorId),
            new
            {
                empresaId = rol.EmpresaId,
                rolId = rol.Id
            },
            rol);
    }

    [HttpPut("{rolId:guid}")]
    public async Task<ActionResult<RolResponse>> Actualizar(
        Guid empresaId,
        Guid rolId,
        [FromBody] ActualizarRolRequest request,
        CancellationToken cancellationToken)
    {
        if (empresaId == Guid.Empty || rolId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "La empresa y el rol deben ser válidos."
            });
        }

        if (string.IsNullOrWhiteSpace(request.Nombre))
        {
            return BadRequest(new
            {
                message = "El nombre del rol es obligatorio."
            });
        }

        var rol = await _rolService.ActualizarAsync(
            empresaId,
            rolId,
            request,
            cancellationToken);

        if (rol is null)
        {
            return Conflict(new
            {
                message = "No fue posible actualizar el rol. Verifique que exista y que no haya otro rol con el mismo nombre."
            });
        }

        return Ok(rol);
    }

}