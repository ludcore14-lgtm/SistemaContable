using System.Globalization;
using System.Net.Mail;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Comunicacion;
public static class AvisosAgendaCorreo{
 static bool Email(string? s)=>!string.IsNullOrWhiteSpace(s)&&MailAddress.TryCreate(s,out var a)&&a.Address==s.Trim()&&s.Contains('@');
 public static DateTimeOffset Inicio(EventoAgenda e)=>new(e.Fecha.ToDateTime(e.Hora),TimeSpan.FromHours(-6));
 static string Escapar(string s)=>s.Replace("\\","\\\\").Replace("\r\n","\\n").Replace("\r","\\n").Replace("\n","\\n").Replace(";","\\;").Replace(",","\\,");
 static string Plegar(string s){var b=new StringBuilder();var bytes=0;foreach(var rune in s.EnumerateRunes()){var n=rune.Utf8SequenceLength;if(bytes+n>75){b.Append("\r\n ");bytes=1;}b.Append(rune.ToString());bytes+=n;}return b.ToString();}
 public static string Calendario(EventoAgenda e,string titulo){var ini=Inicio(e).UtcDateTime;var fin=new DateTimeOffset(e.Fecha.ToDateTime(e.Fin),TimeSpan.FromHours(-6)).UtcDateTime;var lineas=new[]{"BEGIN:VCALENDAR","VERSION:2.0","PRODID:-//KENSEI ERP//Agenda//ES","CALSCALE:GREGORIAN","METHOD:PUBLISH","BEGIN:VEVENT","UID:"+e.Id.ToString("N")+"@kensei.local","SEQUENCE:"+e.Version,"DTSTAMP:"+DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture),"DTSTART:"+ini.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture),"DTEND:"+fin.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture),"SUMMARY:"+Escapar(titulo),"STATUS:CONFIRMED","END:VEVENT","END:VCALENDAR"};return string.Join("\r\n",lineas.Select(Plegar))+"\r\n";}
 public static async Task Cancelar(ApplicationDbContext db,EventoAgenda evento,CancellationToken ct){var avisos=await db.CorreosProgramados.Where(x=>x.EmpresaId==evento.EmpresaId&&x.OrigenId==evento.Id&&x.NombreAdjunto=="Evento.ics"&&x.Estado=="Pendiente").ToListAsync(ct);foreach(var aviso in avisos){aviso.Estado="Cancelado";aviso.Error="Evento cancelado o completado.";} }
 public static async Task<string> Encolar(ApplicationDbContext db,IDataProtectionProvider protection,EventoAgenda evento,Guid usuario,CancellationToken ct){
  var anteriores=await db.CorreosProgramados.Where(x=>x.EmpresaId==evento.EmpresaId&&x.OrigenId==evento.Id&&x.NombreAdjunto=="Evento.ics"&&x.Estado=="Pendiente"&&x.VersionOrigen!=evento.Version).ToListAsync(ct);
  foreach(var anterior in anteriores){anterior.Estado="Cancelado";anterior.Error="El evento se modificó; se sustituyó el aviso automático.";}
  if(evento.Estado!="Pendiente"){await db.SaveChangesAsync(ct);return "No se envían avisos de un evento cancelado o completado.";}
  var cuenta=await db.CuentasCorreo.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==evento.EmpresaId&&x.UsuarioId==usuario&&x.Activa,ct);
  if(cuenta==null||(cuenta.Proveedor=="Outlook"?cuenta.RefreshToken=="":cuenta.Secreto=="")){await db.SaveChangesAsync(ct);return "Evento guardado. No se programaron correos: configura una cuenta activa para este usuario y empresa.";}
  var correoPerfil=await db.Usuarios.AsNoTracking().Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.Correo).SingleOrDefaultAsync(ct);var correoUsuario=Email(correoPerfil)?correoPerfil!.Trim():cuenta.Direccion.Trim();
  string? destino=null;
  if(evento.PacienteId!=null){var paciente=await db.PacientesConsulta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==evento.PacienteId&&x.EmpresaId==evento.EmpresaId,ct);if(paciente?.ClienteId!=null)destino=await db.Clientes.AsNoTracking().Where(x=>x.Id==paciente.ClienteId&&x.EmpresaId==evento.EmpresaId&&x.Activo).Select(x=>x.Correo).SingleOrDefaultAsync(ct);else if(!string.IsNullOrWhiteSpace(paciente?.Identificacion)){var matches=await db.Clientes.AsNoTracking().Where(x=>x.EmpresaId==evento.EmpresaId&&x.Activo&&(x.Identificacion==paciente.Identificacion||x.NumeroIdentificacion==paciente.Identificacion)).Select(x=>x.Correo).Take(2).ToListAsync(ct);if(matches.Count==1)destino=matches[0];}}
  else destino=Email(evento.Contacto)?evento.Contacto:correoUsuario;
  var faltaCorreoCliente=evento.PacienteId!=null&&!Email(destino);var destinatarios=new[]{destino,correoUsuario}.Where(Email).Select(x=>x!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();if(destinatarios.Length==0){await db.SaveChangesAsync(ct);return "Evento guardado. No se enviarán correos: registra un correo válido para el usuario o cliente.";}
  var ahora=DateTimeOffset.UtcNow;var inicio=Inicio(evento);if(inicio<=ahora){await db.SaveChangesAsync(ct);return "Evento guardado. No se envían avisos automáticos de eventos que ya comenzaron.";}
  var empresa=await db.Empresas.Where(x=>x.Id==evento.EmpresaId).Select(x=>x.Nombre).SingleAsync(ct);
  var titulo=evento.Tipo=="Consulta"?"Cita en "+empresa:evento.Titulo+" · "+empresa;
  var fecha=evento.Fecha.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture)+" a las "+evento.Hora.ToString("h:mm tt",CultureInfo.GetCultureInfo("en-US"))+" (Guatemala)";
  var ini=inicio.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture);var fin=new DateTimeOffset(evento.Fecha.ToDateTime(evento.Fin),TimeSpan.FromHours(-6)).UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture);
  var url="https://calendar.google.com/calendar/render?action=TEMPLATE&text="+Uri.EscapeDataString(titulo)+"&dates="+ini+"/"+fin;
  var texto=titulo+"\nFecha: "+fecha+"\n\n¿Deseas agregarlo a tu calendario?\nAgregar a Google Calendar: "+url+"\nTambién puedes abrir el archivo Evento.ics adjunto en tu calendario.\nSi ya lo agregaste, no necesitas volver a agregarlo con el recordatorio.";
  var protector=protection.CreateProtector("SistemaContable.Correo.v1");var calendario=protector.Protect(Convert.ToBase64String(Encoding.UTF8.GetBytes(Calendario(evento,titulo))));
  async Task Agregar(string asunto,DateTimeOffset fechaEnvio,string receptor){if(await db.CorreosProgramados.AnyAsync(x=>x.EmpresaId==evento.EmpresaId&&x.OrigenId==evento.Id&&x.VersionOrigen==evento.Version&&x.Asunto==asunto&&x.Destinatario==receptor&&x.NombreAdjunto=="Evento.ics",ct))return;db.CorreosProgramados.Add(new CorreoProgramado{EmpresaId=evento.EmpresaId,UsuarioId=usuario,Destinatario=receptor,Asunto=asunto,Mensaje=texto,EnviarUtc=fechaEnvio,TipoOrigen=evento.Tipo,OrigenId=evento.Id,VersionOrigen=evento.Version,AdjuntoProtegido=calendario,NombreAdjunto="Evento.ics"});}
  foreach(var receptor in destinatarios){await Agregar("Confirmación: "+titulo,ahora,receptor);if(inicio.AddHours(-24)>ahora)await Agregar("Recordatorio 24 horas: "+titulo,inicio.AddHours(-24),receptor);}await db.SaveChangesAsync(ct);
  if(faltaCorreoCliente)return "Avisos programados para tu correo. El cliente no los recibirá: registra un correo válido en su perfil.";
  return inicio.AddHours(-24)>ahora?"Confirmación en cola y aviso automático 24 horas antes para el destinatario y tu correo, sin duplicados.":"Confirmación en cola. Faltan menos de 24 horas; no se crea un segundo aviso.";
 }
}
