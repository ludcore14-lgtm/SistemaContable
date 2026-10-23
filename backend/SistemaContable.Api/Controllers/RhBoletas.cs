using System.Globalization;
using System.Net.Mail;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Reportes;
namespace SistemaContable.Api.Controllers;
public sealed record RhBoletaEnvioInput(Guid Version);
public sealed partial class RhController{
 async Task<(RhNomina Nomina,RhNominaDetalle Detalle,RhEmpleado Empleado)> DatosBoleta(Guid empresaId,Guid id,Guid empleadoId,CancellationToken ct){
  var n=await db.Set<RhNomina>().AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==id,ct)??throw new ArgumentException("Nómina inexistente.");
  if(n.Estado!="Pagada")throw new InvalidOperationException("La boleta se emite cuando la nómina está registrada como pagada.");
  var d=await db.Set<RhNominaDetalle>().AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.NominaId==id&&x.EmpleadoId==empleadoId,ct)??throw new ArgumentException("Empleado no incluido en esta nómina.");
  return(n,d,await Empleado(empresaId,empleadoId,ct,false));
 }
 async Task<byte[]> PdfBoleta(Guid empresaId,RhNomina n,RhNominaDetalle d,RhEmpleado e,IConfiguration config,CancellationToken ct){
  var raiz=Path.GetFullPath(config["Reportes:Directorio"]??"Reportes");var folder=CarpetasReportes.Empresa(raiz,empresaId);var ruta=folder==null?null:Path.Combine(folder,"Recursos Humanos","BoletaPago.frx");
  if(ruta==null||!System.IO.File.Exists(ruta))ruta=Path.Combine(raiz,"Originales","Recursos Humanos","BoletaPago.frx");
  if(!System.IO.File.Exists(ruta))throw new InvalidOperationException("No se encuentra el formato editable BoletaPago.frx.");
  var empresa=await db.Empresas.AsNoTracking().SingleAsync(x=>x.Id==empresaId,ct);var logo=await db.ImagenesEmpresa.AsNoTracking().Where(x=>x.EmpresaId==empresaId).Select(x=>x.DataUrl).SingleOrDefaultAsync(ct)??"";
  return ReportesController.Generar(ruta,FormatoBoleta(empresa,n,d,e),logo);
 }
 [NonAction]public static DatosFormato FormatoBoleta(Empresa empresa,RhNomina n,RhNominaDetalle d,RhEmpleado e){
  var p=new Dictionary<string,string>{{"Empresa",empresa.Nombre},{"NitEmpresa",empresa.Nit??""},{"TituloReporte","Boleta individual de pago"},{"Empleado",d.NombreEmpleado},{"CodigoEmpleado",e.Codigo},{"Periodo",n.Desde.ToString("dd/MM/yyyy")+" al "+n.Hasta.ToString("dd/MM/yyyy")},{"TipoNomina",n.Tipo},{"EstadoNomina",n.Estado},{"ReferenciaPago",n.ReferenciaPago},{"Dias",d.Dias.ToString("0.##",CultureInfo.InvariantCulture)},{"Total",d.Neto.ToString("N2",CultureInfo.InvariantCulture)},{"Fecha",DateTime.UtcNow.AddHours(-6).ToString("dd/MM/yyyy")}};
  var lineas=new List<Dictionary<string,object?>>();
  void Linea(string nombre,decimal ingreso,decimal descuento)=>lineas.Add(new(){{"Descripcion",nombre},{"Cantidad",ingreso},{"Importe",descuento}});
  Linea(n.Tipo=="Sueldos"?"Sueldo ordinario":"Prestación: "+n.Tipo,d.Sueldo,0);Linea("Bonificación incentivo",d.Bonificacion,0);Linea("Extras y otros ingresos",d.Extras,0);Linea("IGSS laboral",0,d.IgssLaboral);Linea("ISR",0,d.Isr);Linea("Otros descuentos autorizados",0,d.Descuentos);Linea("TOTALES",d.Sueldo+d.Bonificacion+d.Extras,d.IgssLaboral+d.Isr+d.Descuentos);
  return new(p,lineas);
 }
 [HttpGet("nominas/{id:guid}/boletas/{empleadoId:guid}"),RhAcceso("rh.nomina.ver")]
 public async Task<IActionResult> Boleta(Guid empresaId,Guid id,Guid empleadoId,[FromServices]IConfiguration config,CancellationToken ct){var(n,d,e)=await DatosBoleta(empresaId,id,empleadoId,ct);var bytes=await PdfBoleta(empresaId,n,d,e,config,ct);Response.Headers.CacheControl="no-store";return Ok(new{pdfBase64=Convert.ToBase64String(bytes),nombre=$"Boleta {e.Codigo} {n.Hasta:yyyy-MM-dd}.pdf"});}
 [HttpGet("nominas/{id:guid}/boletas/{empleadoId:guid}/envios"),RhAcceso("rh.nomina.ver")]
 public async Task<IActionResult> EnviosBoleta(Guid empresaId,Guid id,Guid empleadoId,CancellationToken ct){var(n,d,e)=await DatosBoleta(empresaId,id,empleadoId,ct);Response.Headers.CacheControl="no-store";return Ok(new{correo=e.Correo,envios=await db.CorreosProgramados.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.TipoOrigen=="RhBoleta"&&x.OrigenId==d.Id).OrderByDescending(x=>x.CreatedAtUtc).Take(20).Select(x=>new{x.Id,x.Destinatario,x.Estado,x.Error,x.CreatedAtUtc,x.EnviadoUtc}).ToListAsync(ct)});}
 [HttpPost("nominas/{id:guid}/boletas/{empleadoId:guid}/enviar"),RhAcceso("rh.nomina.editar")]
 public async Task<IActionResult> EnviarBoleta(Guid empresaId,Guid id,Guid empleadoId,RhBoletaEnvioInput input,[FromServices]IConfiguration config,[FromServices]IDataProtectionProvider protection,CancellationToken ct){
  var acceso=new InicioController(db){ControllerContext=ControllerContext};if(!await acceso.Puede(empresaId,"rh.nomina.ver",ct))return Forbid();
  await using var tx=await db.Database.BeginTransactionAsync(ct);await Bloquear(empresaId,ct);var(n,d,e)=await DatosBoleta(empresaId,id,empleadoId,ct);Version(n,input.Version);
  if(!MailAddress.TryCreate(e.Correo,out var address)||address.Address!=e.Correo.Trim())throw new ArgumentException("Registra un correo válido en el expediente del empleado antes de enviar.");
  if(!await db.CuentasCorreo.AnyAsync(x=>x.EmpresaId==empresaId&&x.UsuarioId==Actor&&x.Activa,ct))throw new ArgumentException("Solicita al administrador configurar y activar tu cuenta de correo antes de enviar.");
  if(await db.CorreosProgramados.AnyAsync(x=>x.EmpresaId==empresaId&&x.TipoOrigen=="RhBoleta"&&x.OrigenId==d.Id&&(x.Estado=="Pendiente"||x.Estado=="Procesando"||x.Estado=="Enviado"||x.Estado=="Revisar"),ct))throw new InvalidOperationException("Esta boleta ya está enviada o tiene un envío pendiente de revisión. Consulta el historial.");
  var job=await PrepararEnvioBoleta(empresaId,n,d,e,config,protection,ct);
  db.CorreosProgramados.Add(job);Auditar(empresaId,d.Id,"Boleta programada por correo",job.Id.ToString());await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Ok(new{job.Id,job.Estado});
 }
 async Task<CorreoProgramado> PrepararEnvioBoleta(Guid empresaId,RhNomina n,RhNominaDetalle d,RhEmpleado e,IConfiguration config,IDataProtectionProvider protection,CancellationToken ct){
  var bytes=await PdfBoleta(empresaId,n,d,e,config,ct);var job=new CorreoProgramado{EmpresaId=empresaId,UsuarioId=Actor,Destinatario=e.Correo.Trim(),Asunto=$"Boleta de pago · {n.Desde:dd/MM/yyyy} al {n.Hasta:dd/MM/yyyy}",Mensaje=$"Hola {d.NombreEmpleado},\n\nAdjuntamos tu boleta individual de pago del período {n.Desde:dd/MM/yyyy} al {n.Hasta:dd/MM/yyyy}.\nConsulta con Recursos Humanos cualquier duda sobre el desglose.",EnviarUtc=DateTimeOffset.UtcNow,TipoOrigen="RhBoleta",OrigenId=d.Id,NombreAdjunto=$"Boleta {e.Codigo} {n.Hasta:yyyy-MM-dd}.pdf",AdjuntoProtegido=protection.CreateProtector("SistemaContable.Correo.v1").Protect(Convert.ToBase64String(bytes))};
  return job;
 }
 [HttpPost("nominas/{id:guid}/boletas/enviar-todas"),RhAcceso("rh.nomina.editar")]
 public async Task<IActionResult> EnviarTodasBoletas(Guid empresaId,Guid id,RhBoletaEnvioInput input,[FromServices]IConfiguration config,[FromServices]IDataProtectionProvider protection,CancellationToken ct){
  var acceso=new InicioController(db){ControllerContext=ControllerContext};if(!await acceso.Puede(empresaId,"rh.nomina.ver",ct))return Forbid();
  await using var tx=await db.Database.BeginTransactionAsync(ct);await Bloquear(empresaId,ct);
  var n=await db.Set<RhNomina>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresaId,ct)??throw new ArgumentException("Nómina inexistente.");Version(n,input.Version);
  if(n.Estado!="Pagada")throw new InvalidOperationException("Solo se pueden enviar boletas de una nómina pagada.");
  if(!await db.CuentasCorreo.AnyAsync(x=>x.EmpresaId==empresaId&&x.UsuarioId==Actor&&x.Activa,ct))throw new ArgumentException("Solicita al administrador configurar y activar tu cuenta de correo antes de enviar.");
  var empleados=await(from d in db.Set<RhNominaDetalle>().AsNoTracking() join e in db.Set<RhEmpleado>().AsNoTracking() on d.EmpleadoId equals e.Id where d.EmpresaId==empresaId&&d.NominaId==id&&e.EmpresaId==empresaId orderby d.NombreEmpleado select new{Detalle=d,Empleado=e}).ToListAsync(ct);
  var bloqueados=await(from envio in db.CorreosProgramados.AsNoTracking() join d in db.Set<RhNominaDetalle>() on envio.OrigenId equals (Guid?)d.Id where envio.EmpresaId==empresaId&&d.EmpresaId==empresaId&&d.NominaId==id&&envio.TipoOrigen=="RhBoleta"&&(envio.Estado=="Pendiente"||envio.Estado=="Procesando"||envio.Estado=="Enviado"||envio.Estado=="Revisar") select d.Id).ToListAsync(ct);var existentes=bloqueados.ToHashSet();
  var resultados=new List<object>();var programados=0;
  foreach(var fila in empleados){var d=fila.Detalle;var e=fila.Empleado;
   if(existentes.Contains(d.Id)){resultados.Add(new{empleadoId=e.Id,nombre=d.NombreEmpleado,estado="Omitido",motivo="Ya enviada, pendiente o requiere revisión."});continue;}
   if(!MailAddress.TryCreate(e.Correo,out var address)||address.Address!=e.Correo.Trim()){resultados.Add(new{empleadoId=e.Id,nombre=d.NombreEmpleado,estado="Sin correo válido",motivo="Corrige el correo en el expediente y vuelve a intentar."});continue;}
   var job=await PrepararEnvioBoleta(empresaId,n,d,e,config,protection,ct);db.CorreosProgramados.Add(job);Auditar(empresaId,d.Id,"Boleta programada por correo",job.Id.ToString());programados++;resultados.Add(new{empleadoId=e.Id,nombre=d.NombreEmpleado,estado="Programado",motivo="Se enviará un correo individual con su propia boleta."});
  }
  if(programados>0){Auditar(empresaId,n.Id,"Envío masivo de boletas",$"Programadas: {programados}; omitidas: {empleados.Count-programados}");await db.SaveChangesAsync(ct);}await tx.CommitAsync(ct);Response.Headers.CacheControl="no-store";return Ok(new{total=empleados.Count,programados,omitidos=empleados.Count-programados,resultados});
 }

}
