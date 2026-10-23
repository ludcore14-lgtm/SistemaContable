using Microsoft.AspNetCore.DataProtection;
using SistemaContable.Api.Services.Comunicacion;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
public sealed record EventoInput(string Titulo,string Tipo,DateOnly Fecha,TimeOnly Hora,TimeOnly Fin,string Responsable,string Contacto,string Notas,string Estado,Guid? PacienteId,int Version);
[ApiController][Route("api/empresas/{empresaId:guid}/agenda")]
public sealed class AgendaController(ApplicationDbContext db,IDataProtectionProvider? correoProtection=null):ControllerBase{
 [HttpGet]public async Task<IActionResult> Listar(Guid empresaId,DateOnly desde,DateOnly hasta,CancellationToken ct){if(hasta<desde||hasta.DayNumber-desde.DayNumber>370)return BadRequest("Rango de calendario inválido.");var verConsultas=await new InicioController(db){ControllerContext=ControllerContext}.Puede(empresaId,"consultas.ver",ct);return Ok(await db.EventosAgenda.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Fecha>=desde&&x.Fecha<=hasta&&(verConsultas||(x.Tipo!="Cita"&&x.Tipo!="Consulta"))).OrderBy(x=>x.Fecha).ThenBy(x=>x.Hora).Select(x=>new{x.Id,x.Titulo,x.Tipo,x.Fecha,x.Hora,x.Fin,x.Responsable,x.Contacto,x.Notas,x.Estado,x.Version}).ToListAsync(ct));}
 [HttpPost]public Task<IActionResult> Crear(Guid empresaId,EventoInput p,CancellationToken ct)=>Guardar(empresaId,null,p,ct);
 [HttpPut("{id:guid}")]public Task<IActionResult> Editar(Guid empresaId,Guid id,EventoInput p,CancellationToken ct)=>Guardar(empresaId,id,p,ct);
 async Task<IActionResult> Guardar(Guid empresa,Guid? id,EventoInput p,CancellationToken ct){
 if(string.IsNullOrWhiteSpace(p.Titulo)||p.Titulo.Length>160||p.Tipo is not ("Cita" or "Recordatorio")||p.Estado is not ("Pendiente" or "Completado" or "Cancelado")||p.Fecha==default||p.Fin<=p.Hora||p.Responsable.Length>160||p.Contacto.Length>160||p.Notas.Length>2000||p.PacienteId!=null)return BadRequest("Revisa título, fecha, horario y datos del evento.");
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
 var e=id==null?new EventoAgenda{EmpresaId=empresa}:await db.EventosAgenda.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct);if(e==null)return NotFound();if(e.Tipo=="Consulta")return Conflict("Edita esta cita desde Consultas.");if(id!=null&&e.Version!=p.Version)return Conflict("El evento cambió. Actualiza el calendario.");
 if((e.Tipo=="Cita"||p.Tipo=="Cita")&&!await new InicioController(db){ControllerContext=ControllerContext}.Puede(empresa,"consultas.ver",ct))return Forbid();
 e.Titulo=p.Titulo.Trim();e.Tipo=p.Tipo;e.Fecha=p.Fecha;e.Hora=p.Hora;e.Fin=p.Fin;e.Responsable=p.Responsable.Trim();e.Contacto=p.Contacto.Trim();e.Notas=p.Notas;e.Estado=p.Estado;e.Usuario=User.Identity?.Name??User.FindFirstValue("sub")??"";if(id==null)db.EventosAgenda.Add(e);else{e.Version++;e.UpdatedAtUtc=DateTimeOffset.UtcNow;}
 try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){return Conflict("El evento cambió. Actualiza el calendario.");}if(correoProtection!=null&&Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var autor))e.CorreoAviso=await AvisosAgendaCorreo.Encolar(db,correoProtection,e,autor,ct);await tx.CommitAsync(ct);return Ok(e);
 }
}
