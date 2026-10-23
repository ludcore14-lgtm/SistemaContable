using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;

[ApiController, Route("api/admin"), Authorize(Policy = "SuperUsuario")]
public sealed class PermisosAdminController(ApplicationDbContext db) : ControllerBase
{
    public sealed record PermisosInput(Guid[] PermisoIds);
    [HttpGet("permisos")]
    public async Task<IActionResult> Catalogo(CancellationToken ct) { await new SistemaContable.Api.Services.Seguridad.PermisoCatalogoService(db).SincronizarAsync(ct); return Ok(await db.Permisos.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Modulo).ThenBy(x => x.Nombre).Select(x => new { x.Id, x.Codigo, x.Nombre, x.Modulo, x.Descripcion }).ToListAsync(ct)); }
    [HttpGet("empresas/{empresaId:guid}/roles/{rolId:guid}/permisos")]
    public async Task<IActionResult> Obtener(Guid empresaId, Guid rolId, CancellationToken ct)
    {
        if (!await db.Roles.AnyAsync(x => x.Id == rolId && x.EmpresaId == empresaId, ct)) return NotFound();
        return Ok(await db.RolPermisos.Where(x => x.RolId == rolId).Select(x => x.PermisoId).ToArrayAsync(ct));
    }
    [HttpPut("empresas/{empresaId:guid}/roles/{rolId:guid}/permisos")]
    public async Task<IActionResult> Guardar(Guid empresaId, Guid rolId, PermisosInput input, CancellationToken ct)
    {
        if (input.PermisoIds == null) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await db.Roles.AnyAsync(x => x.Id == rolId && x.EmpresaId == empresaId && x.Activo, ct)) return NotFound();
        var ids = input.PermisoIds.Distinct().ToArray();
        if (await db.Permisos.CountAsync(x => ids.Contains(x.Id) && x.Activo, ct) != ids.Length) return BadRequest(new { message = "Hay permisos que no existen o están inactivos." });
        db.RolPermisos.RemoveRange(await db.RolPermisos.Where(x => x.RolId == rolId).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
        db.RolPermisos.AddRange(ids.Select(id => new RolPermiso { RolId = rolId, PermisoId = id }));
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return NoContent();
    }
}
