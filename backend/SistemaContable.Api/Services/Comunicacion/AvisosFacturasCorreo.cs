using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Comunicacion;
public static class AvisosFacturasCorreo{
 public const string Adjunto="Vencimiento.ics";
 static bool Email(string? s)=>!string.IsNullOrWhiteSpace(s)&&MailAddress.TryCreate(s,out var a)&&a.Address==s.Trim()&&s.Contains('@');
 public static DateTimeOffset FechaAviso(DateOnly vencimiento)=>new(vencimiento.AddDays(-1).ToDateTime(new TimeOnly(9,0)),TimeSpan.FromHours(-6));
 public static async Task<Guid?> Autor(ApplicationDbContext db,Guid empresa,string tipo,Guid origen,CancellationToken ct){
  if(tipo=="Pago")return await db.FacturasCompra.AsNoTracking().Where(x=>x.Id==origen&&x.EmpresaId==empresa).Select(x=>(Guid?)x.UsuarioId).SingleOrDefaultAsync(ct);
  var auditoria=await (from c in db.CuentasCobrarVenta.AsNoTracking() join f in db.PreparacionesFacturaVenta.AsNoTracking() on c.FacturaId equals f.Id where c.Id==origen&&c.EmpresaId==empresa&&f.EmpresaId==empresa select f.AuditoriaJson).SingleOrDefaultAsync(ct);
  if(string.IsNullOrWhiteSpace(auditoria))return null;
  try{var eventos=JsonSerializer.Deserialize<List<EventoVenta>>(auditoria,new JsonSerializerOptions(JsonSerializerDefaults.Web));var primero=eventos?.FirstOrDefault();if(primero==null)return null;if(primero.UsuarioId!=null)return primero.UsuarioId;return await db.Usuarios.AsNoTracking().Where(x=>x.NombreUsuario==primero.Usuario).Select(x=>(Guid?)x.Id).SingleOrDefaultAsync(ct);}catch(JsonException){return null;}
 }
 public static async Task<bool> Recibe(ApplicationDbContext db,Guid empresa,Guid usuario,Guid? autor,CancellationToken ct) {
  if(autor==null)return false;if(autor==usuario)return true;
  return await db.UsuarioEmpresas.AsNoTracking().AnyAsync(m=>m.EmpresaId==empresa&&m.UsuarioId==autor&&m.Activo&&m.JefeUsuarioId==usuario&&db.Usuarios.Any(u=>u.Id==autor&&u.Activo&&!u.Bloqueado),ct);
 }
 public static async Task Sincronizar(ApplicationDbContext db,IDataProtectionProvider protection,CancellationToken ct,DateTimeOffset? reloj=null){
  var ahora=reloj??DateTimeOffset.UtcNow;
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
  await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'Kensei-AvisosFacturas',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Avisos financieros ocupados',1;",ct);
  var cuentas=await (from c in db.CuentasCorreo.AsNoTracking() join u in db.Usuarios.AsNoTracking() on c.UsuarioId equals u.Id where c.Activa&&u.Activo&&!u.Bloqueado&&db.Empresas.Any(e=>e.Id==c.EmpresaId&&e.Activa)&&(u.EsSuperUsuario||db.UsuarioEmpresas.Any(m=>m.EmpresaId==c.EmpresaId&&m.UsuarioId==u.Id&&m.Activo)) select new{Cuenta=c,Usuario=u}).ToListAsync(ct);
  var pendientes=await db.CorreosProgramados.Where(x=>x.NombreAdjunto==Adjunto&&x.Estado=="Pendiente").ToListAsync(ct);
  var revisados=new HashSet<(Guid,Guid)>();var autores=new Dictionary<(Guid,string,Guid),Guid?>();
  foreach(var c in cuentas){
   revisados.Add((c.Cuenta.EmpresaId,c.Usuario.Id));
   var destino=Email(c.Usuario.Correo)?c.Usuario.Correo!.Trim():c.Cuenta.Direccion.Trim();
   var configurada=Email(destino)&&(c.Cuenta.Proveedor=="Outlook"?c.Cuenta.RefreshToken!="":c.Cuenta.Secreto!="");
   var inicio=new InicioController(db){ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,c.Usuario.Id.ToString())},"worker"))}}};
   var resumen=(OkObjectResult)await inicio.Resumen(c.Cuenta.EmpresaId,ct);var json=JsonSerializer.SerializeToElement(resumen.Value,new JsonSerializerOptions(JsonSerializerDefaults.Web));
   var validos=new Dictionary<(string,Guid),DateOnly>();
   foreach(var grupo in new[]{"cobros","pagos"})foreach(var p in json.GetProperty(grupo).EnumerateArray()){
    var tipo=p.GetProperty("tipo").GetString()!;var id=Guid.Parse(p.GetProperty("id").GetString()!);var fecha=DateOnly.ParseExact(p.GetProperty("fecha").GetString()!,"yyyy-MM-dd",CultureInfo.InvariantCulture);
    var clave=(c.Cuenta.EmpresaId,tipo,id);if(!autores.TryGetValue(clave,out var autor)){autor=await Autor(db,c.Cuenta.EmpresaId,tipo,id,ct);autores[clave]=autor;}
    if(!await Recibe(db,c.Cuenta.EmpresaId,c.Usuario.Id,autor,ct)||!configurada||fecha==DateOnly.MinValue)continue;
    validos[(tipo,id)]=fecha;
    var enviar=FechaAviso(fecha);if(enviar<ahora.AddMinutes(-5)||new DateTimeOffset(fecha.ToDateTime(new TimeOnly(9,0)),TimeSpan.FromHours(-6))<=ahora)continue;
    var existente=await db.CorreosProgramados.SingleOrDefaultAsync(x=>x.EmpresaId==c.Cuenta.EmpresaId&&x.UsuarioId==c.Usuario.Id&&x.TipoOrigen==tipo&&x.OrigenId==id&&x.EnviarUtc==enviar&&x.NombreAdjunto==Adjunto,ct);if(existente!=null){if(existente.Estado=="Cancelado"){existente.Estado="Pendiente";existente.Error="";existente.Destinatario=destino;}continue;}
    var titulo=p.GetProperty("titulo").GetString()??"Factura";var evento=new EventoAgenda{Id=id,EmpresaId=c.Cuenta.EmpresaId,Titulo="Vencimiento: "+titulo,Fecha=fecha,Hora=new(9,0),Fin=new(9,30)};
    var calendario=AvisosAgendaCorreo.Calendario(evento,evento.Titulo);
    var texto="Aviso de vencimiento de factura para el empleado responsable o su jefe asignado.\n"+tipo+": "+titulo+"\nVencimiento: "+fecha.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture)+"\nEste aviso se programa a las 9:00 AM del día anterior, hora de Guatemala.\nPuedes agregar la fecha a tu calendario con el archivo adjunto.";
    db.CorreosProgramados.Add(new(){EmpresaId=c.Cuenta.EmpresaId,UsuarioId=c.Usuario.Id,Destinatario=destino,Asunto="Vencimiento de factura: "+titulo,Mensaje=texto,EnviarUtc=enviar,TipoOrigen=tipo,OrigenId=id,AdjuntoProtegido=protection.CreateProtector("SistemaContable.Correo.v1").Protect(Convert.ToBase64String(Encoding.UTF8.GetBytes(calendario))),NombreAdjunto=Adjunto});
   }
   foreach(var anterior in pendientes.Where(x=>x.EmpresaId==c.Cuenta.EmpresaId&&x.UsuarioId==c.Usuario.Id)){
    if(!configurada||anterior.OrigenId==null||!validos.TryGetValue((anterior.TipoOrigen,anterior.OrigenId.Value),out var fecha)||FechaAviso(fecha)!=anterior.EnviarUtc||!string.Equals(destino,anterior.Destinatario,StringComparison.OrdinalIgnoreCase)){anterior.Estado="Cancelado";anterior.Error="La factura se pagó, anuló o modificó, o cambió el acceso del autor.";}
   }
  }
  foreach(var anterior in pendientes.Where(x=>!revisados.Contains((x.EmpresaId,x.UsuarioId)))){anterior.Estado="Cancelado";anterior.Error="Usuario, empresa o cuenta de correo sin acceso.";}
  await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
 }
}
