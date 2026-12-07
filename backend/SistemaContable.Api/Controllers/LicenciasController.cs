using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;

namespace SistemaContable.Api.Controllers;

[ApiController, Authorize, Route("api/empresas/{empresaId:guid}/licencia")]
public sealed class LicenciasController(ApplicationDbContext db, IConfiguration config) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Estado(Guid empresaId, CancellationToken ct)
    {
        var activos = await db.Usuarios.CountAsync(x => x.EmpresaId == empresaId && x.Activo && !x.EsPropietario && x.TipoAcceso != TipoAccesoUsuario.Empleado && x.TipoAcceso != TipoAccesoUsuario.Estudiante && x.TipoAcceso != TipoAccesoUsuario.Cajero, ct);
        ContratoLicencia? c = null; string? errorLicencia = null;
        try { c = await new LicenciasService(db, config).Leer(empresaId, ct); } catch (ArgumentException) { errorLicencia = "La licencia instalada no pudo validarse. Instala una renovación válida o contacta a soporte."; }
        var pendienteActivacion = await db.LicenciasEmpresa.AnyAsync(x => x.EmpresaId == empresaId && x.Revision == 0, ct);
        Response.Headers.CacheControl = "no-store";
        var actor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var propietario = await db.Usuarios.AnyAsync(u => u.Id == actor && u.Activo && u.EsPropietario, ct);
        if (!propietario) {
            var codigos = await (from m in db.UsuarioEmpresas join ur in db.UsuarioEmpresaRoles on m.Id equals ur.UsuarioEmpresaId join rol in db.Roles on ur.RolId equals rol.Id join rp in db.RolPermisos on rol.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where m.EmpresaId == empresaId && m.UsuarioId == actor && m.Activo && rol.EmpresaId == empresaId && rol.Activo && p.Activo select p.Codigo).Distinct().ToListAsync(ct);
            var acceso = codigos.Select(PoliticaLicencia.ModuloPermiso).Where(m => m != null && (c == null || PoliticaLicencia.Permite(c, m))).Distinct().ToArray();
            return Ok(new { estado = pendienteActivacion ? "activacion_pendiente" : errorLicencia != null ? "invalida" : c == null ? "sin_activar" : PoliticaLicencia.Estado(c, PoliticaLicencia.Hoy),
                aviso = pendienteActivacion || errorLicencia != null ? "Contacta a soporte para revisar el acceso de la empresa." : c == null ? null : PoliticaLicencia.Aviso(c, PoliticaLicencia.Hoy),
                diasRestantes = c == null ? (int?)null : c.Hasta.DayNumber - PoliticaLicencia.Hoy.DayNumber,
                modulosAcceso = pendienteActivacion || errorLicencia != null ? Array.Empty<string>() : acceso });
        }
        return Ok(new { estado = pendienteActivacion ? "activacion_pendiente" : errorLicencia != null ? "invalida" : c == null ? "sin_activar" : PoliticaLicencia.Estado(c, PoliticaLicencia.Hoy), contrato = c,
            usuariosActivos = activos, disponibles = c == null ? (int?)null : Math.Max(0, c.UsuariosActivos - activos),
            aviso = pendienteActivacion ? "Activa la licencia de esta empresa para habilitar sus módulos." : errorLicencia ?? (c == null ? "Licenciamiento pendiente de activar. La instalación actual mantiene su acceso." : PoliticaLicencia.Aviso(c, PoliticaLicencia.Hoy)),
            hoy = PoliticaLicencia.Hoy, diasRestantes = c == null ? (int?)null : c.Hasta.DayNumber - PoliticaLicencia.Hoy.DayNumber, avisosAntes = new[] { 15, 7 }, diasGracia = 1, modulosDisponibles = PoliticaLicencia.Modulos,
            cupos = PoliticaLicencia.Cupos, emisorConfigurado = !string.IsNullOrWhiteSpace(config["Licencias:ClavePublicaPem"]) });
    }
    [HttpPost("activar"), Authorize(Policy = "SuperUsuario"), RequestSizeLimit(24000)]
    public async Task<IActionResult> Activar(Guid empresaId, LicenciaFirmada documento, CancellationToken ct)
    {
        ContratoLicencia c;
        try { c = PoliticaLicencia.Verificar(documento, config["Licencias:ClavePublicaPem"]); }
        catch (ArgumentException e) { return BadRequest(new { message = e.Message }); }
        if (c.EmpresaId != empresaId) return BadRequest(new { message = "Esta licencia pertenece a otra empresa." });
        var hoy = PoliticaLicencia.Hoy;
        if (c.Desde > hoy || c.Hasta < hoy) return BadRequest(new { message = "La licencia debe estar vigente para activarla." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sp_getapplock @Resource={"Kensei.Licencia." + empresaId}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51001, 'No se pudo reservar la licencia.', 1;", ct);
        var actual = await db.LicenciasEmpresa.SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct);
        if (actual != null && c.Revision <= actual.Revision) return Conflict(new { message = "La renovación debe tener una revisión superior a la instalada." });
        var activos = await db.Usuarios.CountAsync(x => x.EmpresaId == empresaId && x.Activo && !x.EsPropietario && x.TipoAcceso != TipoAccesoUsuario.Empleado && x.TipoAcceso != TipoAccesoUsuario.Estudiante && x.TipoAcceso != TipoAccesoUsuario.Cajero, ct);
        if (activos > c.UsuariosActivos) return Conflict(new { message = $"Hay {activos} usuarios activos; la licencia permite {c.UsuariosActivos}. Desactiva cuentas o solicita ampliar el cupo." });
        if (actual == null) { actual = new LicenciaEmpresa { EmpresaId = empresaId }; db.LicenciasEmpresa.Add(actual); }
        actual.Revision = c.Revision; actual.DocumentoJson = JsonSerializer.Serialize(documento, PoliticaLicencia.Json);
        actual.InstaladaUtc = DateTimeOffset.UtcNow; actual.InstaladaPor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return await Estado(empresaId, ct);
    }
}
