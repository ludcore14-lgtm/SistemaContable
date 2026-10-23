using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;

public sealed record FichaMedicaInput(int Version, string? EstadoAlergias, string? Alergias,
    string? AntecedentesPersonales, string? AntecedentesFamiliares, string? MedicamentosActuales);

[ApiController]
[Route("api/empresas/{empresaId:guid}/consultas/pacientes/{pacienteId:guid}/ficha-medica")]
public sealed class FichaMedicaController(ApplicationDbContext db) : ControllerBase
{
    async Task<bool> Permiso(Guid empresa, bool editar, CancellationToken ct)
    {
        var acceso = new InicioController(db) { ControllerContext = ControllerContext };
        return await acceso.Puede(empresa, "consultas.medicos", ct)
            && await acceso.Puede(empresa, editar ? "consultas.editar" : "consultas.ver", ct);
    }

    [HttpGet]
    public async Task<IActionResult> Ver(Guid empresaId, Guid pacienteId, CancellationToken ct)
    {
        if (!await Permiso(empresaId, false, ct)) return Forbid();
        if (!await db.PacientesConsulta.AnyAsync(x => x.EmpresaId == empresaId && x.Id == pacienteId, ct)) return NotFound();
        Response.Headers.CacheControl = "no-store";
        var ficha = await db.FichasMedicas.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.PacienteId == pacienteId)
            .OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct);
        return Ok(ficha ?? new FichaMedica { EmpresaId = empresaId, PacienteId = pacienteId });
    }

    [HttpGet("historial")]
    public async Task<IActionResult> Historial(Guid empresaId, Guid pacienteId, CancellationToken ct)
    {
        if (!await Permiso(empresaId, false, ct)) return Forbid();
        if (!await db.PacientesConsulta.AnyAsync(x => x.EmpresaId == empresaId && x.Id == pacienteId, ct)) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return Ok(await db.FichasMedicas.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.PacienteId == pacienteId)
            .OrderByDescending(x => x.Version).ToListAsync(ct));
    }

    [HttpPut]
    public async Task<IActionResult> Guardar(Guid empresaId, Guid pacienteId, FichaMedicaInput p, CancellationToken ct)
    {
        if (!await Permiso(empresaId, true, ct)) return Forbid();
        var alergias = p.Alergias?.Trim() ?? "";
        if (p.Version < 0 || p.EstadoAlergias is not ("SinEvaluar" or "SinConocidas" or "Registradas")
            || alergias.Length > 2000 || (p.AntecedentesPersonales?.Length ?? 0) > 5000
            || (p.AntecedentesFamiliares?.Length ?? 0) > 5000 || (p.MedicamentosActuales?.Length ?? 0) > 5000)
            return BadRequest("Revisa el estado de alergias y la longitud de los antecedentes.");
        if ((p.EstadoAlergias == "Registradas") != (alergias.Length > 0))
            return BadRequest("Describe las alergias registradas. Para los otros estados deja la descripción vacía.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var recurso = $"ficha-medica-{empresaId}-{pacienteId}";
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Expediente ocupado',1;", ct);
        if (!await db.PacientesConsulta.AnyAsync(x => x.EmpresaId == empresaId && x.Id == pacienteId, ct)) return NotFound();
        var version = await db.FichasMedicas.Where(x => x.EmpresaId == empresaId && x.PacienteId == pacienteId)
            .MaxAsync(x => (int?)x.Version, ct) ?? 0;
        if (p.Version != version) return Conflict("La ficha fue actualizada por otro usuario. Vuelve a abrirla para revisar los cambios.");
        var autor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var nombre = await db.Usuarios.Where(x => x.Id == autor).Select(x => (x.Nombre + " " + x.Apellidos).Trim()).SingleAsync(ct);
        var ficha = new FichaMedica {
            EmpresaId = empresaId, PacienteId = pacienteId, Version = version + 1,
            EstadoAlergias = p.EstadoAlergias!, Alergias = alergias,
            AntecedentesPersonales = p.AntecedentesPersonales?.Trim() ?? "",
            AntecedentesFamiliares = p.AntecedentesFamiliares?.Trim() ?? "",
            MedicamentosActuales = p.MedicamentosActuales?.Trim() ?? "", UsuarioId = autor, Profesional = nombre
        };
        db.FichasMedicas.Add(ficha);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(ficha);
    }
}
