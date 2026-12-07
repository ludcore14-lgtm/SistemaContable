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
        public TipoAccesoUsuario TipoAcceso { get; set; } = TipoAccesoUsuario.Operador;
        [Required, MaxLength(200)] public string Nombres { get; set; } = "";
        [Required, MaxLength(200)] public string Apellidos { get; set; } = "";
        [EmailAddress, MaxLength(200)] public string? Correo { get; set; }
        [MaxLength(100)] public string? Area { get; set; }
        public Guid? BodegaPosId { get; set; }
        [Required, MaxLength(256)] public string Password { get; set; } = "";
        [MaxLength(50), RegularExpression(@"^[a-z0-9][a-z0-9._-]{1,49}$")] public string? NombreUsuario { get; set; }
    }
    public sealed record PerfilInput([Required, MaxLength(200)] string Nombres, [Required, MaxLength(200)] string Apellidos, [EmailAddress, MaxLength(200)] string? Correo, bool Activo, [MaxLength(100)] string? Area, TipoAccesoUsuario TipoAcceso = TipoAccesoUsuario.Operador, Guid? BodegaPosId = null);
    public sealed record AccesoInput(bool Activo, Guid[] RolIds, Guid? JefeUsuarioId = null);
    private static object Publico(Usuario u, Guid? bodegaPosId = null) => new { u.Id, Nombres = u.Nombre, u.Apellidos, u.Correo, u.NombreUsuario, u.Activo, u.TipoAcceso, u.EsSuperUsuario, u.Area, BodegaPosId = bodegaPosId, u.IntentosFallidos, Bloqueado = u.Bloqueado && (u.BloqueadoHastaUtc == null || u.BloqueadoHastaUtc > DateTimeOffset.UtcNow), u.BloqueadoHastaUtc };
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        if (EmpresaActual is not Guid empresa) return Forbid();
        var usuarios = await UsuariosEmpresa.AsNoTracking().OrderBy(x => x.NombreUsuario).ToListAsync(ct);
        var bodegas = await db.UsuarioEmpresas.AsNoTracking().Where(x => x.EmpresaId == empresa && x.BodegaPosId != null).ToDictionaryAsync(x => x.UsuarioId, x => x.BodegaPosId, ct);
        return Ok(usuarios.Select(u => Publico(u, bodegas.GetValueOrDefault(u.Id))));
    }
    [HttpPost]
    public async Task<IActionResult> Crear(UsuarioInput input, CancellationToken ct)
    {
        if (EmpresaActual is not Guid empresa || !await db.Empresas.AnyAsync(x => x.Id == empresa && x.Activa, ct)) return Forbid();
        if (!Enum.IsDefined(input.TipoAcceso) || input.Administrador && input.TipoAcceso != TipoAccesoUsuario.Operador) return BadRequest(new { message = "Una cuenta cajero no puede ser administradora; crea esa cuenta como usuario general." });
        if (input.TipoAcceso == TipoAccesoUsuario.Cajero && (input.BodegaPosId is not Guid bodega || !await db.Bodegas.AnyAsync(x => x.Id == bodega && x.EmpresaId == empresa && x.Activo, ct))) return BadRequest(new { message = "Asigna una bodega activa para la caja del cajero." });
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
        var user = new Usuario { EmpresaId = empresa, Nombre = input.Nombres.Trim(), Apellidos = input.Apellidos.Trim(), Correo = correo, NombreUsuario = name, Area = string.IsNullOrWhiteSpace(input.Area) ? null : input.Area.Trim(), PasswordHash = passwords.HashPassword(input.Password), EsSuperUsuario = input.Administrador, TipoAcceso = input.TipoAcceso };
        db.Usuarios.Add(user);
        var membership = new UsuarioEmpresa { UsuarioId = user.Id, EmpresaId = empresa, Activo = true, BodegaPosId = input.TipoAcceso == TipoAccesoUsuario.Cajero ? input.BodegaPosId : null };
        db.UsuarioEmpresas.Add(membership);
        if (input.TipoAcceso == TipoAccesoUsuario.Cajero)
        {
            var rol = await AsegurarRolCajero(empresa, ct);
            db.UsuarioEmpresaRoles.Add(new UsuarioEmpresaRol { UsuarioEmpresaId = membership.Id, RolId = rol.Id });
        }
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { message = "Hubo un registro simultáneo. Intente guardar de nuevo." }); }
        return StatusCode(201, Publico(user, membership.BodegaPosId));
    }
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, PerfilInput input, CancellationToken ct)
    {
        var user = await UsuariosEmpresa.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return NotFound();
        if (user.EsSuperUsuario && !input.Activo) return BadRequest(new { message = "La cuenta SuperUsuario debe permanecer activa." });
        if (!Enum.IsDefined(input.TipoAcceso) || user.EsSuperUsuario && input.TipoAcceso == TipoAccesoUsuario.Cajero) return BadRequest(new { message = "El perfil de esta cuenta no puede ser cajero." });
        if (input.TipoAcceso == TipoAccesoUsuario.Cajero && (input.BodegaPosId is not Guid bodega || !await db.Bodegas.AnyAsync(x => x.Id == bodega && x.EmpresaId == user.EmpresaId && x.Activo, ct))) return BadRequest(new { message = "Asigna una bodega activa para la caja del cajero." });
        var correo = string.IsNullOrWhiteSpace(input.Correo) ? null : input.Correo.Trim().ToLowerInvariant();
        if (correo != null && await db.Usuarios.AnyAsync(x => x.Id != id && (x.EmpresaId == EmpresaActual || (x.EmpresaId == null && x.EsSuperUsuario)) && (x.Correo == correo || x.NombreUsuario == correo), ct)) return Conflict(new { message = "Ese correo ya está registrado en esta empresa." });
        user.Nombre = input.Nombres.Trim(); user.Apellidos = input.Apellidos.Trim(); user.Correo = correo; user.Activo = input.Activo; user.TipoAcceso = input.TipoAcceso;
        user.Area = string.IsNullOrWhiteSpace(input.Area) ? null : input.Area.Trim();
        if (user.EmpresaId is Guid empresaId)
        {
            var membership = await db.UsuarioEmpresas.SingleOrDefaultAsync(x => x.UsuarioId == id && x.EmpresaId == empresaId, ct);
            if (membership == null) { membership = new UsuarioEmpresa { UsuarioId = id, EmpresaId = empresaId }; db.UsuarioEmpresas.Add(membership); }
            membership.BodegaPosId = input.TipoAcceso == TipoAccesoUsuario.Cajero ? input.BodegaPosId : null;
            if (input.TipoAcceso == TipoAccesoUsuario.Cajero)
            {
                var rol = await AsegurarRolCajero(empresaId, ct);
                db.UsuarioEmpresaRoles.RemoveRange(await db.UsuarioEmpresaRoles.Where(x => x.UsuarioEmpresaId == membership.Id).ToListAsync(ct));
                db.UsuarioEmpresaRoles.Add(new UsuarioEmpresaRol { UsuarioEmpresaId = membership.Id, RolId = rol.Id });
            }
            else if (await db.Roles.AnyAsync(x => x.EmpresaId == empresaId && x.Nombre == "Cajero POS", ct))
            {
                var rolId = await db.Roles.Where(x => x.EmpresaId == empresaId && x.Nombre == "Cajero POS").Select(x => x.Id).SingleAsync(ct);
                db.UsuarioEmpresaRoles.RemoveRange(await db.UsuarioEmpresaRoles.Where(x => x.UsuarioEmpresaId == membership.Id && x.RolId == rolId).ToListAsync(ct));
            }
        }
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException) { return Conflict(new { message = "El correo ya está registrado." }); }
        var bodegaPosId = user.EmpresaId is Guid empresa ? await db.UsuarioEmpresas.Where(x => x.UsuarioId == id && x.EmpresaId == empresa).Select(x => x.BodegaPosId).SingleOrDefaultAsync(ct) : null;
        return Ok(Publico(user, bodegaPosId));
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
        return Ok(new { activo = link?.Activo ?? false, rolIds = roles, bodegaPosId = link?.BodegaPosId, jefeUsuarioId = link?.JefeUsuarioId, jefes = await db.Usuarios.AsNoTracking().Where(u => u.Activo && !u.Bloqueado && (u.EmpresaId == empresaId || u.EmpresaId == null && u.EsSuperUsuario) && u.Id != id && (u.EsSuperUsuario || db.UsuarioEmpresas.Any(m => m.UsuarioId == u.Id && m.EmpresaId == empresaId && m.Activo))).Select(u => new { u.Id, nombre = u.Nombre + " " + u.Apellidos, u.NombreUsuario }).ToListAsync(ct) });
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
        var cuenta = await db.Usuarios.SingleAsync(x => x.Id == id && x.EmpresaId == empresaId, ct);
        var permisosAsignados = await (from rp in db.RolPermisos join p in db.Permisos on rp.PermisoId equals p.Id where ids.Contains(rp.RolId) && p.Activo select p.Codigo).ToListAsync(ct);
        if (cuenta.TipoAcceso != TipoAccesoUsuario.Operador && permisosAsignados.Any(p => !AccesoAutoservicio.Permite(cuenta.TipoAcceso, p)))
            return BadRequest(new { message = cuenta.TipoAcceso == TipoAccesoUsuario.Cajero ? "El cajero solo puede recibir el permiso Usar punto de venta." : "Este perfil no admite los permisos seleccionados." });
        var link = await db.UsuarioEmpresas.SingleOrDefaultAsync(x => x.UsuarioId == id && x.EmpresaId == empresaId, ct);
        if (link == null) { link = new UsuarioEmpresa { UsuarioId = id, EmpresaId = empresaId }; db.UsuarioEmpresas.Add(link); }
        link.Activo = input.Activo; link.JefeUsuarioId = input.JefeUsuarioId;
        db.UsuarioEmpresaRoles.RemoveRange(await db.UsuarioEmpresaRoles.Where(x => x.UsuarioEmpresaId == link.Id).ToListAsync(ct));
        try { await db.SaveChangesAsync(ct); }
        catch (InvalidOperationException ex) when (ex.Message.Contains("cupo")) { return Conflict(new { message = ex.Message }); }
        db.UsuarioEmpresaRoles.AddRange(ids.Select(r => new UsuarioEmpresaRol { UsuarioEmpresaId = link.Id, RolId = r }));
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return NoContent();
    }
    private async Task<Rol> AsegurarRolCajero(Guid empresaId, CancellationToken ct)
    {
        var rol = await db.Roles.SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Nombre == "Cajero POS", ct);
        if (rol == null)
        {
            rol = new Rol { EmpresaId = empresaId, Nombre = "Cajero POS", Descripcion = "Acceso limitado a ventas de contado desde el punto de venta.", Activo = true };
            db.Roles.Add(rol);
        }
        var permiso = await db.Permisos.SingleOrDefaultAsync(x => x.Codigo == "ventas.pos.usar" && x.Activo, ct)
            ?? throw new InvalidOperationException("El permiso de punto de venta no está configurado.");
        if (!await db.RolPermisos.AnyAsync(x => x.RolId == rol.Id && x.PermisoId == permiso.Id, ct))
            db.RolPermisos.Add(new RolPermiso { RolId = rol.Id, PermisoId = permiso.Id });
        return rol;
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
