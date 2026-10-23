using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Empresas;
using SistemaContable.Api.Services.Empresas;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas")]
public sealed class EmpresasController(IEmpresaService empresaService, ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<EmpresaResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyCollection<EmpresaResponse>> GetAll(
        [FromQuery] bool incluirInactivas,
        CancellationToken cancellationToken)
    {
        var all = await empresaService.GetAllAsync(incluirInactivas, cancellationToken);
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId)) return [];
        if (!Guid.TryParse(User.FindFirstValue("empresaId"), out var empresaSesion)) return [];
        all = all.Where(x => x.Id == empresaSesion).ToArray();
        if (await db.Usuarios.AnyAsync(x => x.Id == userId && x.Activo && x.EsSuperUsuario, cancellationToken)) return all;
        var ids = await db.UsuarioEmpresas.Where(x => x.UsuarioId == userId && x.Activo).Select(x => x.EmpresaId).ToArrayAsync(cancellationToken);
        return all.Where(x => ids.Contains(x.Id) && x.Activa).ToArray();
    }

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
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var empresa = await empresaService.CreateAsync(request, cancellationToken);
        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var creador = await db.Usuarios.AsNoTracking().SingleAsync(u => u.Id == actorId && u.Activo && u.EsSuperUsuario, cancellationToken);
        if (!creador.EsPropietario) {
        var administrador = new Usuario { EmpresaId = empresa.Id, Nombre = creador.Nombre, Apellidos = creador.Apellidos,
            NombreUsuario = creador.NombreUsuario, Correo = creador.Correo, Area = creador.Area,
            PasswordHash = creador.PasswordHash, EsSuperUsuario = true };
        db.Usuarios.Add(administrador);
        db.UsuarioEmpresas.Add(new UsuarioEmpresa { EmpresaId = empresa.Id, UsuarioId = administrador.Id });
        await db.SaveChangesAsync(cancellationToken);
        }
        db.LicenciasEmpresa.Add(new LicenciaEmpresa { EmpresaId = empresa.Id, Revision = 0, DocumentoJson = "", InstaladaUtc = DateTimeOffset.UtcNow, InstaladaPor = actorId });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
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
