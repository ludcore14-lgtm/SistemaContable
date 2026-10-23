using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Data;
using SistemaContable.Api.Services.Chat;
namespace SistemaContable.Api.Controllers;
public sealed record EnviarChat([Required,MaxLength(4000)] string Texto,Guid SolicitudId);
public sealed record AbrirChat(Guid UsuarioId);
public sealed record LeerChat(long HastaId);
public abstract class ChatBase:ControllerBase {
 protected Guid Actor=>Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
 protected async Task<IActionResult> Ejecutar(Func<Task<object?>> accion){try{Response.Headers.CacheControl="no-store";var r=await accion();return r==null?NoContent():Ok(r);}catch(ChatError e){return StatusCode(e.Estado,new{codigo="chat_no_disponible",message=e.Message});}}
}
[ApiController,Authorize,Route("api/empresas/{empresaId:guid}/chat")]
public sealed class ChatController(ApplicationDbContext db):ChatBase {
 ChatService Servicio=>new(db);
 [HttpGet("resumen")]public Task<IActionResult> Resumen(Guid empresaId,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Resumen(empresaId,Actor,ct));
 [HttpGet("usuarios")]public Task<IActionResult> Usuarios(Guid empresaId,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Usuarios(empresaId,Actor,ct));
 [HttpGet]public Task<IActionResult> Conversaciones(Guid empresaId,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Conversaciones(empresaId,Actor,ct));
 [HttpPost]public Task<IActionResult> Abrir(Guid empresaId,AbrirChat input,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Abrir(empresaId,Actor,input.UsuarioId,ct));
 [HttpGet("{id:guid}/mensajes")]public Task<IActionResult> Mensajes(Guid empresaId,Guid id,CancellationToken ct,long? antesDe=null,long? despuesDe=null)=>Ejecutar(async()=>await Servicio.Mensajes(empresaId,Actor,id,antesDe,despuesDe,false,ct));
 [HttpPost("{id:guid}/mensajes")]public Task<IActionResult> Enviar(Guid empresaId,Guid id,EnviarChat input,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Enviar(empresaId,Actor,id,input.Texto,input.SolicitudId,false,false,ct));
 [HttpPost("{id:guid}/leer")]public Task<IActionResult> Leer(Guid empresaId,Guid id,LeerChat input,CancellationToken ct)=>Ejecutar(async()=>{await Servicio.Leer(empresaId,Actor,id,input.HastaId,false,ct);return null;});
}
[ApiController,Authorize,Route("api/empresas/{empresaId:guid}/chat-soporte")]
public sealed class ChatSoporteController(ApplicationDbContext db):ChatBase {
 ChatService Servicio=>new(db);
 [HttpGet]public Task<IActionResult> Consultar(Guid empresaId,CancellationToken ct,long? antesDe=null,long? despuesDe=null)=>Ejecutar(async()=>await Servicio.Soporte(empresaId,Actor,antesDe,despuesDe,ct));
 [HttpPost]public Task<IActionResult> Enviar(Guid empresaId,EnviarChat input,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Enviar(empresaId,Actor,null,input.Texto,input.SolicitudId,false,true,ct));
 [HttpPost("{id:guid}/leer")]public Task<IActionResult> Leer(Guid empresaId,Guid id,LeerChat input,CancellationToken ct)=>Ejecutar(async()=>{await Servicio.Leer(empresaId,Actor,id,input.HastaId,false,ct);return null;});
}
[ApiController,Authorize,Route("api/soporte")]
public sealed class SoporteOperadorController(ApplicationDbContext db):ChatBase {
 ChatService Servicio=>new(db);
 [HttpGet]public Task<IActionResult> Bandeja(CancellationToken ct)=>Ejecutar(async()=>await Servicio.Bandeja(Actor,ct));
 [HttpGet("{id:guid}/mensajes")]public Task<IActionResult> Mensajes(Guid id,CancellationToken ct,long? antesDe=null,long? despuesDe=null)=>Ejecutar(async()=>await Servicio.Mensajes(Guid.Empty,Actor,id,antesDe,despuesDe,true,ct));
 [HttpPost("{id:guid}/mensajes")]public Task<IActionResult> Enviar(Guid id,EnviarChat input,CancellationToken ct)=>Ejecutar(async()=>await Servicio.Enviar(Guid.Empty,Actor,id,input.Texto,input.SolicitudId,true,false,ct));
 [HttpPost("{id:guid}/leer")]public Task<IActionResult> Leer(Guid id,LeerChat input,CancellationToken ct)=>Ejecutar(async()=>{await Servicio.Leer(Guid.Empty,Actor,id,input.HastaId,true,ct);return null;});
}