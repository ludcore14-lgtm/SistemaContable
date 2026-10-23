using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;
namespace SistemaContable.Api.Controllers;

[ApiController, Route("api/admin/usuarios"), Authorize(Policy = "SuperUsuario")]
public sealed class UsuariosAdminController(ApplicationDbContext db, IPasswordService passwords) : ControllerBase
{
    private Guid? EmpresaActual => Guid.TryParse(User.FindFirstValue("empresaId"), out var id) ? id : null;
    private Guid? Actor => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
    private IQueryable<Usuario> UsuariosEmpresa => db.Usuarios.Where(x => EmpresaActual != null &&
        (x.EmpresaId == EmpresaActual || (x.EmpresaId == null && x.EsSuperUsuario && x.Id == Actor)));
    public sealed class UsuarioInput
    {
        public bool Administrador { get; set; }
        [Required, MaxLength(200)] public string Nombres { get; set; } = "";
        [Required, MaxLength(200)] public string Apellidos { get; set; } = "";
        [EmailAddress, MaxLength(200)] public string? Correo { get; set; }
        [MaxLength(100)] public string? Area { get; set; }
        [Required, MaxLength(256)] public string Password { get; set; } = "";
        [MaxLength(50), RegularExpression(@"^[a-z0-9][a-z0-9._-]{1,49}$")] public string? NombreUsuario { get; set; }
    }
    public sealed record PerfilInput([Required, MaxLength(200)] string Nombres, [Required, MaxLength(200)] string Apellidos, [EmailAddress, MaxLength(200)] string? Correo, bool Activo, [MaxLength(100)] string? Area);
    public sealed record AccesoInput(bool Activo, Guid[] RolIds, Guid? JefeUsuarioId = null);
    private static object Publico(Usuario u) => new { u.Id, Nombres = u.Nombre, u.Apellidos, u.Correo, u.NombreUsuario, u.Activo, u.EsSuperUsuario, u.Area, u.IntentosFallidos, Bloqueado = u.Bloqueado && (u.BloqueadoHastaUtc == null || u.BloqueadoHastaUtc > DateTimeOffset.UtcNow), u.BloqueadoHastaUtc };
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) => EmpresaActual == null ? Forbid() : Ok((await UsuariosEmpresa.AsNoTracking().OrderBy(x => x.NombreUsuario).ToListAsync(ct)).Select(Publico));
    [HttpPost]
    public async Task<IActionResult> Crear(UsuarioInput input, CancellationToken ct)
    {
        if (EmpresaActual is not Guid empresa || !await db.Empresas.AnyAsync(x => x.Id == empresa && x.Activa, ct)) return Forbid();
        if (input.Administrador && !await db.Usuarios.AnyAsync(x => x.Id == Actor && x.EsPropietario && x.Activo, ct)) return Forbid();
        if (!IdentidadLocal.PasswordValida(input.Password)) return BadRequest(new { message = "La contraseña requiere 10 caracteres, una mayúscula y un carácter especial." });
        var correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim().ToLowerInvariant();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        // Serialize username allocation so concurrent registrations receive distinct suffixes.
        await db.Database.ExecuteSqlRawAsync("DECLARE @result int; EXEC @result = sp_getapplock @Resource = 'SistemaContable.CrearUsuario', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000; IF @result < 0 THROW 51001, 'No se pudo reservar el nombre de usuario. Intente de nuevo.', 1;", ct);
        if (correo != null && await db.Usuarios.AnyAsync(x => (x.EmpresaId == empresa || (x.EmpresaId == null && x.EsSuperUsuario)) && (x.Correo == correo || x.NombreUsuario == correo), ct)) return Conflict(new { message = "Ese correo ya está registrado en esta empresa." });
        var prefix = IdentidadLocal.BaseUsuario(input.Nombres, input.Apellidos);
        var taken = await db.Usuarios.Where(x => x.EmpresaId == empresa || (x.EmpresaId == null && x.EsSuperUsuario)).Select(x => x.NombreUsuario).ToListAsync(ct);
        var solicitado = string.IsNullOrWhiteSpace(input.NombreUsuario) ? null : input.NombreUsuario.Trim().ToLowerInvariant();
        var name = solicitado ?? prefix; var suffix = 1;
        if (solicitado != null && taken.Contains(name, StringComparer.OrdinalIgnoreCase)) return Conflict(new { message = "Ese nombre de usuario ya existe en esta empresa." });
        while (taken.Contains(name, StringComparer.OrdinalIgnoreCase)) name = prefix + suffix++;
        var user = new Usuario { EmpresaId = empresa, Nombre = input.Nombres.Trim(), Apellidos = input.Apellidos.Trim(), Correo = correo, NombreUsuario = name, Area = string.IsNullOrWhiteSpace(input.Area) ? null : input.Area.Trim(), PasswordHash = passwords.HashPassword(input.Password), EsSuperUsuario = input.Administrador };
        db.Usuarios.Add(user);
        db.UsuarioEmpresas.Add(new UsuarioEmpresa { UsuarioId = user.Id, EmpresaId = empresa, Activo = true });
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { message = "Hubo un registro simultáneo. Intente guardar de nuevo." }); }
        return StatusCode(201, Publico(user));
    }
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, PerfilInput input, CancellationToken ct)
    {
        var user = await UsuariosEmpresa.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return NotFound();
        if (user.EsSuperUsuario && !input.Activo) return BadRequest(new { message = "La cuenta SuperUsuario debe permanecer activa." });
        var correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim().ToLowerInvariant();
        if (correo != null && await db.Usuarios.AnyAsync(x => x.Id != id && (x.EmpresaId == EmpresaActual || (x.EmpresaId == null && x.EsSuperUsuario)) && (x.Correo == correo || x.NombreUsuario == correo), ct)) return Conflict(new { message = "Ese correo ya está registrado en esta empresa." });
        user.Nombre = input.Nombres.Trim(); user.Apellidos = input.Apellidos.Trim(); user.Correo = correo; user.Activo = input.Activo;
        user.Area = string.IsNullOrWhiteSpace(input.Area) ? null : input.Area.Trim();
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException) { return Conflict(new { message = "El correo ya está registrado." }); }
        return Ok(Publico(user));
    }
    [HttpPost("{id:guid}/desbloquear")]
    public async Task<IActionResult> Desbloquear(Guid id, CancellationToken ct)
    {
        var updated = await UsuariosEmpresa.Where(x => x.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.IntentosFallidos, 0).SetProperty(x => x.Bloqueado, false)
            .SetProperty(x => x.BloqueadoHastaUtc, (DateTimeOffset?)null), ct);
        return updated == 0 ? NotFound() : NoContent();
    }
    [HttpGet("{id:guid}/empresas/{empresaId:guid}")]
    public async Task<IActionResult> Acceso(Guid id, Guid empresaId, CancellationToken ct)
    {
        if (EmpresaActual != empresaId || !await UsuariosEmpresa.AnyAsync(x => x.Id == id, ct)) return NotFound();
        var link = await db.UsuarioEmpresas.AsNoTracking().SingleOrDefaultAsync(x => x.UsuarioId == id && x.EmpresaId == empresaId, ct);
        var roles = link == null ? [] : await db.UsuarioEmpresaRoles.Where(x => x.UsuarioEmpresaId == link.Id).Select(x => x.RolId).ToArrayAsync(ct);
        return Ok(new { activo = link?.Activo ?? false, rolIds = roles, jefeUsuarioId = link?.JefeUsuarioId, jefes = await db.Usuarios.AsNoTracking().Where(u => u.Activo && !u.Bloqueado && (u.EmpresaId == empresaId || u.EmpresaId == null && u.EsSuperUsuario) && u.Id != id && (u.EsSuperUsuario || db.UsuarioEmpresas.Any(m => m.UsuarioId == u.Id && m.EmpresaId == empresaId && m.Activo))).Select(u => new { u.Id, nombre = u.Nombre + " " + u.Apellidos, u.NombreUsuario }).ToListAsync(ct) });
    }
    [HttpPut("{id:guid}/empresas/{empresaId:guid}")]
    public async Task<IActionResult> Asignar(Guid id, Guid empresaId, AccesoInput input, CancellationToken ct)
    {
        if (EmpresaActual != empresaId) return NotFound();
        if (input.RolIds == null) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await db.Usuarios.AnyAsync(x => x.Id == id && x.EmpresaId == empresaId && !x.EsSuperUsuario, ct) || !await db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activa, ct)) return NotFound();
        if (input.JefeUsuarioId is Guid jefe) {
            if (jefe == id || !await db.Usuarios.AnyAsync(u => u.Id == jefe && u.Activo && !u.Bloqueado && (u.EmpresaId == empresaId || u.EmpresaId == null && u.EsSuperUsuario) && (u.EsSuperUsuario || db.UsuarioEmpresas.Any(m => m.UsuarioId == jefe && m.EmpresaId == empresaId && m.Activo)), ct)) return BadRequest(new { message = "El jefe debe ser otro usuario activo con acceso a esta empresa." });
            var vistos = new HashSet<Guid> { id }; Guid? actual = jefe;
            while (actual is Guid siguiente) { if (!vistos.Add(siguiente)) return BadRequest(new { message = "La asignación de jefes no puede formar un ciclo." }); actual = await db.UsuarioEmpresas.Where(m => m.UsuarioId == siguiente && m.EmpresaId == empresaId).Select(m => m.JefeUsuarioId).SingleOrDefaultAsync(ct); }
        }
        var ids = input.RolIds.Distinct().ToArray();
        if (await db.Roles.CountAsync(x => ids.Contains(x.Id) && x.EmpresaId == empresaId && x.Activo, ct) != ids.Length) return BadRequest(new { message = "Todos los roles deben pertenecer a esta empresa y estar activos." });
        var link = await db.UsuarioEmpresas.SingleOrDefaultAsync(x => x.UsuarioId == id && x.EmpresaId == empresaId, ct);
        if (link == null) { link = new UsuarioEmpresa { UsuarioId = id, EmpresaId = empresaId }; db.UsuarioEmpresas.Add(link); }
        link.Activo = input.Activo; link.JefeUsuarioId = input.JefeUsuarioId;
        db.UsuarioEmpresaRoles.RemoveRange(await db.UsuarioEmpresaRoles.Where(x => x.UsuarioEmpresaId == link.Id).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
        db.UsuarioEmpresaRoles.AddRange(ids.Select(r => new UsuarioEmpresaRol { UsuarioEmpresaId = link.Id, RolId = r }));
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return NoContent();
    }
    public sealed record PasswordInput([Required, MaxLength(256)] string Password);
    [HttpPost("{id:guid}/password")]
    public async Task<IActionResult> Password(Guid id, PasswordInput input, CancellationToken ct)
    {
        if (!IdentidadLocal.PasswordValida(input.Password)) return BadRequest(new { message = "La contraseña requiere 10 caracteres, una mayúscula y un carácter especial." });
        var user = await UsuariosEmpresa.SingleOrDefaultAsync(x => x.Id == id && !x.EsSuperUsuario, ct);
        if (user == null) return NotFound();
        user.PasswordHash = passwords.HashPassword(input.Password);
        user.IntentosFallidos = 0; user.Bloqueado = false; user.BloqueadoHastaUtc = null;
        await db.SaveChangesAsync(ct);
        JwtTokenService.NuevaSesion(user.Id);
        return NoContent();
    }
}
