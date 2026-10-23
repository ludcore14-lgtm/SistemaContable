using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;

public sealed record AgregarTratamientoInput(int VersionFicha);
public sealed partial class ConsultasController
{
 [HttpGet("horarios")]
 public async Task<IActionResult> Horarios(Guid empresaId, DateOnly desde, DateOnly hasta, string profesional, Guid? excluirId, CancellationToken ct)
 {
  if (desde == default || hasta < desde || hasta.DayNumber - desde.DayNumber > 31 || string.IsNullOrWhiteSpace(profesional) || profesional.Length > 160)
   return BadRequest("Selecciona un período de hasta 31 días y un profesional.");
  if (excluirId.HasValue && !await db.EventosAgenda.AnyAsync(x => x.Id == excluirId && x.EmpresaId == empresaId && x.Tipo == "Consulta", ct)) return NotFound();
  Response.Headers.CacheControl = "no-store";
  return Ok(await db.EventosAgenda.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.Tipo == "Consulta" && x.Estado != "Cancelado" && x.Fecha >= desde && x.Fecha <= hasta && x.Responsable == profesional.Trim() && x.Id != excluirId)
   .OrderBy(x => x.Fecha).ThenBy(x => x.Hora).Select(x => new { x.Id, x.Fecha, x.Hora, x.Fin, x.Estado }).ToListAsync(ct));
 }

 [HttpGet("citas/{id:guid}/reprogramaciones")]
 public async Task<IActionResult> Reprogramaciones(Guid empresaId, Guid id, CancellationToken ct)
 {
  if (!await db.EventosAgenda.AnyAsync(x => x.Id == id && x.EmpresaId == empresaId && x.Tipo == "Consulta", ct)) return NotFound();
  Response.Headers.CacheControl = "no-store";
  return Ok(await db.ReprogramacionesCita.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.CitaId == id).OrderByDescending(x => x.VersionCita).ToListAsync(ct));
 }

 [HttpPost("{id:guid}/medicamentos-actuales")]
 public async Task<IActionResult> AgregarTratamiento(Guid empresaId, Guid id, AgregarTratamientoInput input, CancellationToken ct)
 {
  var acceso = new InicioController(db) { ControllerContext = ControllerContext };
  if (!await acceso.Puede(empresaId, "consultas.editar", ct) || !await acceso.Puede(empresaId, "consultas.medicos", ct)) return Forbid();
  if (input.VersionFicha < 0) return BadRequest("Revisa la versión de la ficha médica.");
  var consulta = await db.ConsultasAgenda.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.EmpresaId == empresaId, ct);
  if (consulta == null) return NotFound();
  if (string.IsNullOrWhiteSpace(consulta.Recetario)) return BadRequest("La consulta no tiene un tratamiento registrado.");
  await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
  var recurso = $"ficha-medica-{empresaId}-{consulta.PacienteId}";
  await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Expediente ocupado',1;", ct);
  // La consulta es la clave de idempotencia: un reintento no vuelve a añadir el tratamiento.
  if (await db.FichasMedicas.AnyAsync(x => x.EmpresaId == empresaId && x.ConsultaOrigenId == id, ct)) return Ok(new { agregado = true, yaAgregado = true });
  var anterior = await db.FichasMedicas.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.PacienteId == consulta.PacienteId).OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct);
  if ((anterior?.Version ?? 0) != input.VersionFicha) return Conflict("La ficha cambió. Actualízala antes de agregar el tratamiento; los datos anteriores se conservaron.");
  var bloque = $"Tratamiento del {consulta.Fecha:dd/MM/yyyy} · {consulta.Profesional}\n{consulta.Recetario.Trim()}";
  var medicamentos = string.IsNullOrWhiteSpace(anterior?.MedicamentosActuales) ? bloque : anterior.MedicamentosActuales.TrimEnd() + "\n\n" + bloque;
  if (medicamentos.Length > 5000) return BadRequest("Los medicamentos actuales superarían 5000 caracteres. Revisa la ficha antes de agregar el tratamiento. No se recortó ni reemplazó información.");
  var autor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
  var nombre = await db.Usuarios.Where(u => u.Id == autor).Select(u => (u.Nombre + " " + u.Apellidos).Trim()).SingleAsync(ct);
  db.FichasMedicas.Add(new FichaMedica {
   EmpresaId = empresaId, PacienteId = consulta.PacienteId, ConsultaOrigenId = id, Version = (anterior?.Version ?? 0) + 1,
   EstadoAlergias = anterior?.EstadoAlergias ?? "SinEvaluar", Alergias = anterior?.Alergias ?? "",
   AntecedentesPersonales = anterior?.AntecedentesPersonales ?? "", AntecedentesFamiliares = anterior?.AntecedentesFamiliares ?? "",
   MedicamentosActuales = medicamentos, UsuarioId = autor, Profesional = nombre
  });
  await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
  return Ok(new { agregado = true, yaAgregado = false });
 }
}
