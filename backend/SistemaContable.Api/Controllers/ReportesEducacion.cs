using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Educacion;
namespace SistemaContable.Api.Controllers;
public sealed partial class ReportesController {
 static string NombreConceptoEducacion(string concepto)=>concepto switch{"Inscripcion"=>"Inscripción","Graduacion"=>"Graduación",_=>concepto};
 async Task<DatosFormato> DatosEducacion(Guid empresa,string formato,Guid? id,Dictionary<string,string> p,CancellationToken ct){
  if(id==null||id==Guid.Empty)throw new ArgumentException("Selecciona un estudiante o recibo guardado.");
  EduPago? pago=null;EduCargo? cargo=null;
  if(formato=="ReciboEducacion"){
   pago=await db.Set<EduPago>().AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new KeyNotFoundException();
   cargo=await db.Set<EduCargo>().AsNoTracking().SingleAsync(x=>x.EmpresaId==empresa&&x.Id==pago.CargoId,ct);id=cargo.EstudianteId;
  }
  var estudiante=await db.Set<EduEstudiante>().AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new KeyNotFoundException();
  var hoy=SaldoEducacion.Hoy;var rows=new List<Dictionary<string,object?>>();
  var usuario=User?.FindFirstValue(ClaimTypes.NameIdentifier)??User?.FindFirstValue("sub");
  p["Usuario"]=Guid.TryParse(usuario,out var usuarioId)?await db.Usuarios.AsNoTracking().Where(x=>x.Id==usuarioId).Select(x=>x.Nombre).SingleOrDefaultAsync(ct)??"":"Vista de diseño";
  p["Numero"]=pago?.Numero??estudiante.Codigo;p["Fecha"]=hoy.ToString("dd/MM/yyyy");p["Moneda"]="GTQ";
  p["Estudiante"]=estudiante.Nombre;p["Carnet"]=estudiante.Codigo;p["Programa"]=estudiante.Programa;
  var periodo=cargo?.PeriodoNombre??(estudiante.PeriodoId==null?"":await db.Set<EduPeriodo>().Where(x=>x.EmpresaId==empresa&&x.Id==estudiante.PeriodoId).Select(x=>x.Nombre).SingleOrDefaultAsync(ct)??"");
  p["DatosEstudiante"]=$"Carnet: {estudiante.Codigo}\nEstudiante: {estudiante.Nombre}\nCarrera / grado: {estudiante.Programa}\nPeríodo: {periodo}";
  string Q(decimal n)=>"Q "+n.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("es-GT"));
  if(pago!=null){
   p["TituloReporte"]="Recibo de pago educativo";p["Estado"]=pago.Anulado?"ANULADO":"Vigente";
   p["AvisoVistaPrevia"]=pago.Anulado?"ANULADO · "+pago.MotivoAnulacion:"";
   p["DatosDerecha"]=$"Recibo: {pago.Numero}\nFecha de pago: {pago.Fecha:dd/MM/yyyy}\nConcepto: {NombreConceptoEducacion(cargo!.Concepto)} · {cargo.Mes:MM/yyyy}\nMétodo: {pago.Metodo}";
   rows.Add(new(){{"Concepto",NombreConceptoEducacion(cargo!.Concepto)},{"Abono",pago.Mensualidad},{"Saldo",pago.SaldoMensualidadDespues}});
   rows.Add(new(){{"Concepto","Mora"},{"Abono",pago.Mora},{"Saldo",pago.SaldoMoraDespues}});
   p["Total"]=Q(pago.Mensualidad+pago.Mora);p["EtiquetaTotal"]="Total recibido";
   p["Observaciones"]=$"Referencia: {pago.Referencia}\nRegistrado por: {pago.Usuario}\nSaldos mostrados inmediatamente después de este pago. Mensualidad y mora pueden abonarse por separado.";
   p["NotaDocumento"]="Comprobante interno de pago. No sustituye una factura fiscal.";
  }else{
   var cargos=await db.Set<EduCargo>().AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.EstudianteId==estudiante.Id&&!x.Anulado).OrderBy(x=>x.Mes).ThenBy(x=>x.Concepto).ToListAsync(ct);
   var pagos=await db.Set<EduPago>().AsNoTracking().Where(x=>x.EmpresaId==empresa&&!x.Anulado&&db.Set<EduCargo>().Any(c=>c.EmpresaId==empresa&&c.Id==x.CargoId&&c.EstudianteId==estudiante.Id)).ToListAsync(ct);
   var solvencia=SolvenciaEducacion.Calcular(cargos,pagos,hoy);p["Estado"]=solvencia.Estado;
   p["DatosDerecha"]=$"Fecha de corte: {hoy:dd/MM/yyyy}\nEstado: {solvencia.Estado}\nMoneda: GTQ";
   p["Total"]=Q(solvencia.Total);p["EtiquetaTotal"]="Total pendiente";
   if(formato=="SolvenciaEducacion"){
    p["TituloReporte"]="Constancia del estado de cuenta";
    foreach(var (nombre,importe) in new[]{("Cargos vencidos",solvencia.Vencido),("Mora pendiente",solvencia.Mora),("Cargos por vencer",solvencia.PorVencer)})rows.Add(new(){{"Concepto",nombre},{"Importe",importe}});
    p["Observaciones"]="Estado: "+solvencia.Estado.ToUpperInvariant()+". Las cuotas futuras no impiden estar solvente.\nEstado calculado con los cargos y pagos registrados a la fecha de corte.";
    p["NotaDocumento"]="Esta constancia no representa pagos ni condonación de saldos. No incluye cuotas que aún no se hayan generado.";
   }else{
    p["TituloReporte"]="Estado de cuenta de educación";
    foreach(var c in cargos){var s=SaldoEducacion.Calcular(c,pagos,hoy);if(s.Mensualidad==0&&s.Mora==0)continue;rows.Add(new(){{"Concepto",$"{NombreConceptoEducacion(c.Concepto)} {c.Mes:MM/yyyy}\n{c.PeriodoNombre}"},{"Vencimiento",(c.Vencimiento??c.Mes.AddDays(15)).ToString("dd/MM/yyyy")},{"Principal",s.Mensualidad},{"Mora",s.Mora}});}
    if(rows.Count==0)rows.Add(new(){{"Concepto","Sin cargos pendientes"},{"Vencimiento",""},{"Principal",0m},{"Mora",0m}});
    p["Observaciones"]=$"Cargos vencidos: {Q(solvencia.Vencido)} · Mora: {Q(solvencia.Mora)} · Por vencer: {Q(solvencia.PorVencer)}.\nSolo las mensualidades generan mora. Los abonos se aplican al cargo seleccionado.";
    p["NotaDocumento"]="Estado informativo de los cargos y pagos registrados. No constituye recibo de pago.";
   }
  }
  return new(p,rows);
 }
}

