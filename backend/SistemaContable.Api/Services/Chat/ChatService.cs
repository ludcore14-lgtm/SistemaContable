using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Chat;
public sealed class ChatError(int estado,string mensaje):Exception(mensaje){public int Estado=>estado;}
public sealed class ChatService(ApplicationDbContext db)
{
 public const string Horario="Lunes a viernes, de 9:00 a 16:00 (Guatemala). Fuera de horario se atienden, según disponibilidad, emergencias en las que el sistema no funcione en absoluto.";
 public Task<bool> Operador(Guid actor,CancellationToken ct)=>db.Usuarios.AnyAsync(u=>u.Id==actor&&u.Activo&&u.EsPropietario&&u.EsSuperUsuario,ct);
 IQueryable<ChatConversacion> Mias(Guid empresa,Guid actor)=>db.ChatConversaciones.Where(c=>c.EmpresaId==empresa&&(c.ParticipanteAId==actor||c.Tipo=="Interno"&&c.ParticipanteBId==actor));
 public async Task<object> Resumen(Guid empresa,Guid actor,CancellationToken ct){
  var propios=Mias(empresa,actor);
  var internos=await db.ChatMensajes.CountAsync(m=>m.EmisorId!=actor&&propios.Any(c=>c.Id==m.ConversacionId&&c.Tipo=="Interno"&&m.Id>(c.ParticipanteAId==actor?c.LeidoA:c.LeidoB)),ct);
  var soporte=await db.ChatMensajes.CountAsync(m=>m.EsSoporte&&propios.Any(c=>c.Id==m.ConversacionId&&c.Tipo=="Soporte"&&m.Id>c.LeidoA),ct);
  var operador=await Operador(actor,ct);var pendientes=operador?await db.ChatMensajes.CountAsync(m=>!m.EsSoporte&&db.ChatConversaciones.Any(c=>c.Id==m.ConversacionId&&c.Tipo=="Soporte"&&m.Id>c.LeidoSoporte),ct):0;
  return new{internos,soporte,operador,pendientes,horario=Horario};
 }
 public async Task<object> Usuarios(Guid empresa,Guid actor,CancellationToken ct)=>await db.Usuarios.AsNoTracking().Where(u=>u.EmpresaId==empresa&&u.Id!=actor&&u.Activo&&!u.EsPropietario&&(u.EsSuperUsuario||db.UsuarioEmpresas.Any(m=>m.EmpresaId==empresa&&m.UsuarioId==u.Id&&m.Activo))).OrderBy(u=>u.Nombre).Select(u=>new{u.Id,nombre=u.Nombre+" "+u.Apellidos,u.NombreUsuario}).ToListAsync(ct);
 public async Task<object> Conversaciones(Guid empresa,Guid actor,CancellationToken ct)=>await Mias(empresa,actor).AsNoTracking().Where(c=>c.Tipo=="Interno").Select(c=>new{
  c.Id,nombre=db.Usuarios.Where(u=>u.Id==(c.ParticipanteAId==actor?c.ParticipanteBId:c.ParticipanteAId)).Select(u=>u.Nombre+" "+u.Apellidos).FirstOrDefault(),
  ultimo=db.ChatMensajes.Where(m=>m.ConversacionId==c.Id).OrderByDescending(m=>m.Id).Select(m=>m.Texto).FirstOrDefault(),
  ultimoId=db.ChatMensajes.Where(m=>m.ConversacionId==c.Id).Select(m=>(long?)m.Id).Max()??0,
  pendientes=db.ChatMensajes.Count(m=>m.ConversacionId==c.Id&&m.EmisorId!=actor&&m.Id>(c.ParticipanteAId==actor?c.LeidoA:c.LeidoB))
 }).OrderByDescending(c=>c.ultimoId).Take(200).ToListAsync(ct);
 async Task Candado(string recurso,CancellationToken ct)=>await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int;EXEC @r=sp_getapplock @Resource={recurso},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;IF @r<0 THROW 51001,'Chat ocupado; vuelve a intentar.',1;",ct);
 async Task<ChatConversacion> Crear(Guid empresa,Guid actor,Guid? otro,string tipo,CancellationToken ct){
  var a=actor;var b=otro;if(tipo=="Interno"&&otro!.Value.CompareTo(actor)<0){a=otro.Value;b=actor;}
  await Candado($"Chat.Conversacion.{empresa}.{tipo}.{a}.{b}",ct);
  var c=await db.ChatConversaciones.SingleOrDefaultAsync(c=>c.EmpresaId==empresa&&c.Tipo==tipo&&c.ParticipanteAId==a&&c.ParticipanteBId==b,ct);
  if(c!=null)return c;c=new(){EmpresaId=empresa,Tipo=tipo,ParticipanteAId=a,ParticipanteBId=b};db.ChatConversaciones.Add(c);await db.SaveChangesAsync(ct);return c;
 }
 public async Task<object> Abrir(Guid empresa,Guid actor,Guid otro,CancellationToken ct){
  if(otro==actor||!await db.Usuarios.AnyAsync(u=>u.Id==otro&&u.EmpresaId==empresa&&u.Activo&&!u.EsPropietario&&(u.EsSuperUsuario||db.UsuarioEmpresas.Any(m=>m.EmpresaId==empresa&&m.UsuarioId==otro&&m.Activo)),ct))throw new ChatError(400,"Selecciona un usuario activo de esta empresa.");
  await using var tx=await db.Database.BeginTransactionAsync(ct);var c=await Crear(empresa,actor,otro,"Interno",ct);await tx.CommitAsync(ct);return new{c.Id};
 }
 async Task<ChatConversacion> Conversacion(Guid empresa,Guid actor,Guid id,bool operador,CancellationToken ct){
  if(operador&&!await Operador(actor,ct))throw new ChatError(403,"Este acceso es exclusivo del propietario de Kensei.");
  var c=operador?await db.ChatConversaciones.SingleOrDefaultAsync(c=>c.Id==id&&c.Tipo=="Soporte",ct):await Mias(empresa,actor).SingleOrDefaultAsync(c=>c.Id==id,ct);
  return c??throw new ChatError(404,"Conversación no disponible.");
 }
 public async Task<object> Mensajes(Guid empresa,Guid actor,Guid id,long? antes,long? despues,bool operador,CancellationToken ct){
  await Conversacion(empresa,actor,id,operador,ct);if(antes<1||despues<0||antes!=null&&despues!=null)throw new ChatError(400,"Paginación inválida.");
  var q=db.ChatMensajes.AsNoTracking().Where(m=>m.ConversacionId==id);
  if(antes!=null)q=q.Where(m=>m.Id<antes);if(despues!=null)q=q.Where(m=>m.Id>despues);
  q=despues!=null?q.OrderBy(m=>m.Id):q.OrderByDescending(m=>m.Id);
  var lista=await q.Take(50).Select(m=>new{m.Id,m.EmisorId,m.Texto,m.EsSoporte,m.CreadoUtc,nombre=db.Usuarios.Where(u=>u.Id==m.EmisorId).Select(u=>u.Nombre+" "+u.Apellidos).FirstOrDefault()}).ToListAsync(ct);
  if(despues==null)lista.Reverse();return new{conversacionId=id,mensajes=lista};
 }
 public async Task<object> Soporte(Guid empresa,Guid actor,long? antes,long? despues,CancellationToken ct){
  var c=await Mias(empresa,actor).SingleOrDefaultAsync(c=>c.Tipo=="Soporte",ct);
  var configurado=await db.Usuarios.AnyAsync(u=>u.EsPropietario&&u.EsSuperUsuario&&u.Activo,ct);
  return new{configurado,horario=Horario,conversacionId=c?.Id,contenido=c==null?null:await Mensajes(empresa,actor,c.Id,antes,despues,false,ct)};
 }
 public async Task<object> Enviar(Guid empresa,Guid actor,Guid? id,string texto,Guid solicitud,bool operador,bool soporte,CancellationToken ct){
  texto=(texto??"").Trim();if(texto.Length==0||texto.Length>4000||solicitud==Guid.Empty)throw new ChatError(400,"Escribe entre 1 y 4,000 caracteres.");
  await using var tx=await db.Database.BeginTransactionAsync(ct);
  ChatConversacion c;if(soporte){c=await Crear(empresa,actor,null,"Soporte",ct);}else{if(id==null)throw new ChatError(404,"Conversación no disponible.");c=await Conversacion(empresa,actor,id.Value,operador,ct);}
  if(!operador&&c.Tipo=="Interno"){
   var otro=c.ParticipanteAId==actor?c.ParticipanteBId:c.ParticipanteAId;
   if(!await db.Usuarios.AnyAsync(u=>u.Id==otro&&u.Activo&&(u.EsPropietario||u.EmpresaId==empresa&&(u.EsSuperUsuario||db.UsuarioEmpresas.Any(m=>m.EmpresaId==empresa&&m.UsuarioId==u.Id&&m.Activo))),ct))throw new ChatError(409,"El destinatario ya no tiene acceso activo.");
  }
  await Candado("Chat.Enviar."+actor,ct);
  var previo=await db.ChatMensajes.SingleOrDefaultAsync(m=>m.ConversacionId==c.Id&&m.EmisorId==actor&&m.SolicitudId==solicitud,ct);
  if(previo!=null){if(previo.Texto!=texto)throw new ChatError(409,"Esta solicitud ya se utilizó con otro mensaje.");await tx.CommitAsync(ct);return new{previo.Id};}
  var desde=DateTimeOffset.UtcNow.AddMinutes(-1);if(await db.ChatMensajes.CountAsync(m=>m.EmisorId==actor&&m.CreadoUtc>=desde,ct)>=30)throw new ChatError(429,"Has enviado muchos mensajes. Espera un minuto.");
  var mensaje=new ChatMensaje{ConversacionId=c.Id,EmisorId=actor,SolicitudId=solicitud,Texto=texto,EsSoporte=operador};db.ChatMensajes.Add(mensaje);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{mensaje.Id};
 }
 public async Task Leer(Guid empresa,Guid actor,Guid id,long hasta,bool operador,CancellationToken ct){
  var c=await Conversacion(empresa,actor,id,operador,ct);
  if(hasta<1||!await db.ChatMensajes.AnyAsync(m=>m.Id==hasta&&m.ConversacionId==id,ct))throw new ChatError(400,"El mensaje no pertenece a esta conversación.");
  var q=db.ChatConversaciones.Where(x=>x.Id==id);
  if(operador)await q.ExecuteUpdateAsync(s=>s.SetProperty(x=>x.LeidoSoporte,x=>x.LeidoSoporte<hasta?hasta:x.LeidoSoporte),ct);
  else if(c.ParticipanteAId==actor)await q.ExecuteUpdateAsync(s=>s.SetProperty(x=>x.LeidoA,x=>x.LeidoA<hasta?hasta:x.LeidoA),ct);
  else await q.ExecuteUpdateAsync(s=>s.SetProperty(x=>x.LeidoB,x=>x.LeidoB<hasta?hasta:x.LeidoB),ct);
 }
 public async Task<object> Bandeja(Guid actor,CancellationToken ct){
  if(!await Operador(actor,ct))throw new ChatError(403,"Este acceso es exclusivo del propietario de Kensei.");
  return await db.ChatConversaciones.AsNoTracking().Where(c=>c.Tipo=="Soporte").Select(c=>new{
   c.Id,c.EmpresaId,empresa=db.Empresas.Where(e=>e.Id==c.EmpresaId).Select(e=>e.Nombre).FirstOrDefault(),
   nombre=db.Usuarios.Where(u=>u.Id==c.ParticipanteAId).Select(u=>u.Nombre+" "+u.Apellidos).FirstOrDefault(),
   ultimo=db.ChatMensajes.Where(m=>m.ConversacionId==c.Id).OrderByDescending(m=>m.Id).Select(m=>m.Texto).FirstOrDefault(),
   ultimoId=db.ChatMensajes.Where(m=>m.ConversacionId==c.Id).Select(m=>(long?)m.Id).Max()??0,
   pendientes=db.ChatMensajes.Count(m=>m.ConversacionId==c.Id&&!m.EsSoporte&&m.Id>c.LeidoSoporte)
  }).OrderByDescending(c=>c.ultimoId).Take(200).ToListAsync(ct);
 }
}