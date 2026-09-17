using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Empresas;
using SistemaContable.Api.Services.Empresas;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas")]
public sealed class EmpresasController(IEmpresaService empresaService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<EmpresaResponse>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyCollection<EmpresaResponse>> GetAll(
        [FromQuery] bool incluirInactivas,
        CancellationToken cancellationToken) =>
        empresaService.GetAllAsync(incluirInactivas, cancellationToken);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EmpresaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmpresaResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var empresa = await empresaService.GetByIdAsync(id, cancellationToken);
        return empresa is null ? NotFound() : Ok(empresa);
    }

    [HttpPost]
    [ProducesResponseType<EmpresaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EmpresaResponse>> Create(
        CreateEmpresaRequest request,
        CancellationToken cancellationToken)
    {
        var empresa = await empresaService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = empresa.Id }, empresa);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<EmpresaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmpresaResponse>> Update(
        Guid id,
        UpdateEmpresaRequest request,
        CancellationToken cancellationToken)
    {
        var empresa = await empresaService.UpdateAsync(id, request, cancellationToken);
        return empresa is null ? NotFound() : Ok(empresa);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var deactivated = await empresaService.DeactivateAsync(id, cancellationToken);
        return deactivated ? NoContent() : NotFound();
    }
}
