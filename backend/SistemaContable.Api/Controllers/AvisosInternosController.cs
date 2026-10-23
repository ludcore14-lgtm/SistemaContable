using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
public sealed record AvisoInternoInput(Guid SolicitudId,[Required] string Destino,[MaxLength(100)] string? CodigoUsuario,Guid? RolId,[Required,MaxLength(200)] string Asunto,[Required,MaxLength(20000)] string Mensaje,DateTimeOffset? EnviarUtc,[Required] string TipoOrigen,Guid OrigenId,int? VersionOrigen);
[ApiController][Route("api/empresas/{empresaId:guid}/avisos-internos")]
public sealed class AvisosInternosController(ApplicationDbContext db):ControllerBase {
 Guid Actor=>Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
 static string? Permiso(string tipo)=>tipo switch{"Recordatorio"=>"agenda.ver","Cita" or "Consulta"=>"consultas.ver","Pago"=>"compras.pagos.ver","Cobro"=>"ventas.cobros.ver",_=>null};
 IQueryable<Usuario> Usuarios(Guid empresa)=>db.Usuarios.AsNoTracking().Where(u=>u.Activo&&(!u.Bloqueado||u.BloqueadoHastaUtc<DateTimeOffset.UtcNow)&&(u.EsSuperUsuario||db.UsuarioEmpresas.Any(m=>m.UsuarioId==u.Id&&m.EmpresaId==empresa&&m.Activo)));
 IQueryable<Usuario> ConPermiso(IQueryable<Usuario> usuarios,Guid empresa,string permiso)=>usuarios.Where(u=>u.EsSuperUsuario||(from m in db.UsuarioEmpresas join ur in db.UsuarioEmpresaRoles on m.Id equals ur.UsuarioEmpresaId join rol in db.Roles on ur.RolId equals rol.Id join rp in db.RolPermisos on rol.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where m.UsuarioId==u.Id&&m.EmpresaId==empresa&&m.Activo&&rol.EmpresaId==empresa&&rol.Activo&&p.Activo&&p.Codigo==permiso select p.Id).Any());
 [HttpGet("opciones")]public async Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct)=>Ok(new{usuarios=await Usuarios(empresaId).OrderBy(u=>u.NombreUsuario).Select(u=>new{u.NombreUsuario,u.Nombre,u.Apellidos}).ToListAsync(ct),grupos=await db.Roles.AsNoTracking().Where(r=>r.EmpresaId==empresaId&&r.Activo).OrderBy(r=>r.Nombre).Select(r=>new{r.Id,r.Nombre}).ToListAsync(ct)});
 [HttpPost]public async Task<IActionResult> Crear(Guid empresaId,AvisoInternoInput p,CancellationToken ct){
 var permiso=Permiso(p.TipoOrigen);if(permiso==null||p.SolicitudId==Guid.Empty||p.OrigenId==Guid.Empty||string.IsNullOrWhiteSpace(p.Asunto)||string.IsNullOrWhiteSpace(p.Mensaje)||p.Destino is not ("Usuario" or "Grupo" or "General"))return BadRequest("Revisa destinatario, asunto, mensaje y evento.");
 if(!await new InicioController(db){ControllerContext=ControllerContext}.Puede(empresaId,permiso,ct))return Forbid();
 var fecha=p.EnviarUtc??DateTimeOffset.UtcNow;if(fecha>DateTimeOffset.UtcNow.AddYears(2))return BadRequest("La programación admite hasta dos años.");
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
 var recurso="avisos-internos-"+empresaId+"-"+Actor;await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int;EXEC @r=sys.sp_getapplock @Resource={recurso},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;IF @r<0 THROW 51000,'Avisos ocupados',1;",ct);
 var huella=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(p))));var previos=await db.AvisosInternos.Where(a=>a.EmpresaId==empresaId&&a.EmisorId==Actor&&a.SolicitudId==p.SolicitudId).ToListAsync(ct);if(previos.Count>0){if(previos.Any(a=>a.Huella!=huella))return Conflict("La solicitud ya se utilizó con otros datos.");await tx.CommitAsync(ct);return Ok(new{destinatarios=previos.Count});}
 if(p.TipoOrigen is "Recordatorio" or "Cita" or "Consulta"){if(!await db.EventosAgenda.AnyAsync(e=>e.Id==p.OrigenId&&e.EmpresaId==empresaId&&e.Tipo==p.TipoOrigen&&e.Estado=="Pendiente"&&e.Version==p.VersionOrigen,ct))return Conflict("El evento cambió o ya no está pendiente. Actualiza el calendario.");}
 else if(p.TipoOrigen=="Pago"){if(!await db.FacturasCompra.AnyAsync(e=>e.Id==p.OrigenId&&e.EmpresaId==empresaId,ct))return BadRequest("Factura de otra empresa o inexistente.");}
 else if(!await db.CuentasCobrarVenta.AnyAsync(e=>e.Id==p.OrigenId&&e.EmpresaId==empresaId,ct))return BadRequest("Cobro de otra empresa o inexistente.");
 var usuarios=Usuarios(empresaId);
 if(p.Destino=="Usuario"){var codigo=(p.CodigoUsuario??"").Trim().TrimStart('@').ToLower();if(codigo.Length==0)return BadRequest("Selecciona el código del usuario.");usuarios=usuarios.Where(u=>u.NombreUsuario.ToLower()==codigo);}
 if(p.Destino=="Grupo"){if(p.RolId==null||!await db.Roles.AnyAsync(r=>r.Id==p.RolId&&r.EmpresaId==empresaId&&r.Activo,ct))return BadRequest("Selecciona un grupo de esta empresa.");usuarios=usuarios.Where(u=>db.UsuarioEmpresas.Any(m=>m.UsuarioId==u.Id&&m.EmpresaId==empresaId&&m.Activo&&db.UsuarioEmpresaRoles.Any(ur=>ur.UsuarioEmpresaId==m.Id&&ur.RolId==p.RolId)));}
 var ids=await ConPermiso(usuarios,empresaId,permiso).Select(u=>u.Id).ToListAsync(ct);if(ids.Count==0)return BadRequest("No hay usuarios activos con permiso para consultar este tipo de recordatorio en el destino elegido.");
 foreach(var id in ids)db.AvisosInternos.Add(new(){EmpresaId=empresaId,EmisorId=Actor,UsuarioId=id,SolicitudId=p.SolicitudId,Huella=huella,Titulo=p.Asunto.Trim(),Mensaje=p.Mensaje,TipoOrigen=p.TipoOrigen,OrigenId=p.OrigenId,VersionOrigen=p.VersionOrigen,EnviarUtc=fecha});await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Ok(new{destinatarios=ids.Count});
 }
 [HttpGet]public async Task<IActionResult> Pendientes(Guid empresaId,CancellationToken ct){
 var codigos=new[]{"agenda.ver","consultas.ver","compras.pagos.ver","ventas.cobros.ver"};var permitidos=new List<string>();foreach(var codigo in codigos)if(await new InicioController(db){ControllerContext=ControllerContext}.Puede(empresaId,codigo,ct))permitidos.Add(codigo);
 return Ok(await db.AvisosInternos.AsNoTracking().Where(a=>a.EmpresaId==empresaId&&a.UsuarioId==Actor&&a.LeidoUtc==null&&a.EnviarUtc<=DateTimeOffset.UtcNow&&((a.TipoOrigen=="Recordatorio"&&permitidos.Contains("agenda.ver"))||((a.TipoOrigen=="Consulta"||a.TipoOrigen=="Cita")&&permitidos.Contains("consultas.ver"))||(a.TipoOrigen=="Pago"&&permitidos.Contains("compras.pagos.ver"))||(a.TipoOrigen=="Cobro"&&permitidos.Contains("ventas.cobros.ver")))&&((a.TipoOrigen!="Recordatorio"&&a.TipoOrigen!="Consulta"&&a.TipoOrigen!="Cita")||db.EventosAgenda.Any(e=>e.EmpresaId==empresaId&&e.Id==a.OrigenId&&e.Estado=="Pendiente"&&e.Version==a.VersionOrigen))).OrderByDescending(a=>a.EnviarUtc).Take(100).Select(a=>new{a.Id,a.Titulo,a.Mensaje,a.EnviarUtc}).ToListAsync(ct));
 }
 [HttpPost("{id:guid}/leer")]public async Task<IActionResult> Leer(Guid empresaId,Guid id,CancellationToken ct){var n=await db.AvisosInternos.Where(a=>a.EmpresaId==empresaId&&a.UsuarioId==Actor&&a.Id==id&&a.EnviarUtc<=DateTimeOffset.UtcNow&&a.LeidoUtc==null).ExecuteUpdateAsync(s=>s.SetProperty(a=>a.LeidoUtc,DateTimeOffset.UtcNow),ct);return n==0?NotFound():NoContent();}
}
