using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
public sealed partial class ReportesController {
 async Task Libro(Guid empresa,string formato,DateOnly desde,DateOnly hasta,Guid? cuenta,Dictionary<string,string> p,List<Dictionary<string,object?>> rows,CancellationToken ct){
  var catalogo=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa).ToDictionaryAsync(x=>x.Id,ct);
  var lines=await (from a in db.AsientosContables.AsNoTracking() join d in db.DetallesAsiento on a.Id equals d.AsientoContableId where a.EmpresaId==empresa&&!a.Anulado&&a.Fecha<=hasta orderby a.Fecha,a.Numero,d.Linea select new{a.Id,a.Fecha,a.Numero,a.Concepto,a.DocumentoReferencia,d.CuentaContableId,d.Descripcion,d.Debe,d.Haber}).ToListAsync(ct);
  if(lines.Any(l=>!catalogo.ContainsKey(l.CuentaContableId)))throw new ArgumentException("Hay movimientos sin una cuenta válida de esta empresa.");
  string Nombre(Guid id)=>catalogo[id].Codigo+" · "+catalogo[id].Nombre;
  void P(string name,decimal value)=>p[name]=value.ToString("0.00",Inv);
  if(formato is "LibroDiario" or "LibroMayor"){
   if(formato=="LibroMayor"&&(cuenta==null||!catalogo.ContainsKey(cuenta.Value)))throw new ArgumentException("Selecciona una cuenta de esta empresa.");
   var selected=lines.Where(l=>formato!="LibroMayor"||l.CuentaContableId==cuenta).ToArray();var saldo=selected.Where(l=>l.Fecha<desde).Sum(l=>l.Debe-l.Haber);P("SaldoInicial",saldo);if(cuenta!=null&&catalogo.ContainsKey(cuenta.Value))p["Cuenta"]=Nombre(cuenta.Value);
   var period=selected.Where(l=>l.Fecha>=desde).ToArray();foreach(var l in period){saldo+=l.Debe-l.Haber;rows.Add(new(){{"FechaAsiento",$"{l.Fecha:dd/MM/yyyy} · #{l.Numero}"},{"ConceptoReferencia",l.Concepto+" · "+l.DocumentoReferencia},{"Cuenta",Nombre(l.CuentaContableId)},{"Descripcion",l.Descripcion??""},{"Debe",l.Debe},{"Haber",l.Haber},{"Saldo",saldo}});}P("TotalDebe",period.Sum(x=>x.Debe));P("TotalHaber",period.Sum(x=>x.Haber));P("Diferencia",period.Sum(x=>x.Debe-x.Haber));P("SaldoFinal",saldo);p["AsientosVigentes"]=period.Select(x=>x.Id).Distinct().Count().ToString();p["AsientosAnulados"]=(await db.AsientosContables.CountAsync(a=>a.EmpresaId==empresa&&a.Anulado&&a.Fecha>=desde&&a.Fecha<=hasta,ct)).ToString();
  }else{
   var cuentas=lines.GroupBy(l=>l.CuentaContableId).Select(g=>new{Cuenta=catalogo[g.Key],Inicial=g.Where(x=>x.Fecha<desde).Sum(x=>x.Debe-x.Haber),Debe=g.Where(x=>x.Fecha>=desde).Sum(x=>x.Debe),Haber=g.Where(x=>x.Fecha>=desde).Sum(x=>x.Haber),Final=g.Sum(x=>x.Debe-x.Haber)}).OrderBy(x=>x.Cuenta.Codigo).ToArray();
   if(formato=="BalanceComprobacion"){
    foreach(var c in cuentas.Where(c=>c.Inicial!=0||c.Debe!=0||c.Haber!=0))rows.Add(new(){{"Cuenta",Nombre(c.Cuenta.Id)},{"InicialDeudor",Math.Max(c.Inicial,0)},{"InicialAcreedor",Math.Max(-c.Inicial,0)},{"Debe",c.Debe},{"Haber",c.Haber},{"FinalDeudor",Math.Max(c.Final,0)},{"FinalAcreedor",Math.Max(-c.Final,0)}});
    foreach(var name in new[]{"InicialDeudor","InicialAcreedor","Debe","Haber","FinalDeudor","FinalAcreedor"})P("Total"+name,rows.Sum(r=>Convert.ToDecimal(r[name])));P("DiferenciaInicial",cuentas.Sum(c=>c.Inicial));P("DiferenciaMovimientos",cuentas.Sum(c=>c.Debe-c.Haber));P("DiferenciaFinal",cuentas.Sum(c=>c.Final));
   }else{
    decimal Signo(TipoCuenta t)=>t is TipoCuenta.Pasivo or TipoCuenta.Patrimonio or TipoCuenta.Ingreso?-1:1;
    decimal Suma(TipoCuenta t,bool saldo)=>cuentas.Where(c=>c.Cuenta.Tipo==t).Sum(c=>(saldo?c.Final:c.Debe-c.Haber)*Signo(t));
    bool general=formato=="BalanceGeneral";var tipos=general?new[]{TipoCuenta.Activo,TipoCuenta.Pasivo,TipoCuenta.Patrimonio}:new[]{TipoCuenta.Ingreso,TipoCuenta.Costo,TipoCuenta.Gasto};
    foreach(var tipo in tipos)foreach(var c in cuentas.Where(c=>c.Cuenta.Tipo==tipo)){var importe=(general?c.Final:c.Debe-c.Haber)*Signo(tipo);if(importe!=0)rows.Add(new(){{"Grupo",tipo.ToString()},{"Cuenta",Nombre(c.Cuenta.Id)},{"Importe",importe}});}
    var acumulado=Suma(TipoCuenta.Ingreso,true)-Suma(TipoCuenta.Costo,true)-Suma(TipoCuenta.Gasto,true);P("TotalActivo",Suma(TipoCuenta.Activo,true));P("TotalPasivo",Suma(TipoCuenta.Pasivo,true));P("TotalPatrimonio",Suma(TipoCuenta.Patrimonio,true));P("ResultadoAcumulado",acumulado);P("PasivoPatrimonioResultado",Suma(TipoCuenta.Pasivo,true)+Suma(TipoCuenta.Patrimonio,true)+acumulado);P("Diferencia",Suma(TipoCuenta.Activo,true)-Suma(TipoCuenta.Pasivo,true)-Suma(TipoCuenta.Patrimonio,true)-acumulado);P("TotalIngresos",Suma(TipoCuenta.Ingreso,false));P("TotalCostos",Suma(TipoCuenta.Costo,false));P("TotalGastos",Suma(TipoCuenta.Gasto,false));P("ResultadoPeriodo",Suma(TipoCuenta.Ingreso,false)-Suma(TipoCuenta.Costo,false)-Suma(TipoCuenta.Gasto,false));
   }
  }p["Observaciones"]="Vista preliminar para revisión. No sustituye libros con folios autorizados.";
 }
 async Task Resumen(Guid empresa,string formato,DateOnly desde,DateOnly hasta,string agrupacion,Dictionary<string,string> p,List<Dictionary<string,object?>> rows,CancellationToken ct){
  if(agrupacion is not("Dia" or "Semana" or "Mes"))throw new ArgumentException("Agrupa por día, semana o mes.");
  DateOnly Periodo(DateOnly f)=>agrupacion=="Mes"?new(f.Year,f.Month,1):agrupacion=="Semana"?f.AddDays(-(((int)f.DayOfWeek+6)%7)):f;
  var values=new List<(DateOnly Fecha,string Moneda,decimal Base,decimal Iva,decimal Total,decimal Nota,int Documentos)>();
  if(formato=="ResumenVentas"){
   var fs=await db.PreparacionesFacturaVenta.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Fecha>=desde&&x.Fecha<=hasta&&x.Estado!="Anulada").ToListAsync(ct);
   foreach(var f in fs){var d=Parse(f.DatosJson)!;values.Add((f.Fecha,S(d["moneda"]),decimal.Parse(S(d["base"]),Inv),decimal.Parse(S(d["impuesto"]),Inv),f.Total,0,1));}
   var notas=await db.NotasCreditoVenta.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Fecha>=desde&&x.Fecha<=hasta&&x.Estado!="Anulada").ToListAsync(ct);foreach(var n in notas)values.Add((n.Fecha,n.Moneda,0,0,0,n.Total,0));
  }else{
   var fs=await db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Fecha>=desde&&x.Fecha<=hasta&&!db.AsientosContables.Any(a=>a.Id==x.AsientoId&&a.EmpresaId==empresa&&a.Anulado)).ToListAsync(ct);foreach(var f in fs)values.Add((f.Fecha,f.Moneda,f.Neto,f.Iva,f.Total,0,1));
  }
  foreach(var g in values.GroupBy(x=>(Periodo:Periodo(x.Fecha),x.Moneda)).OrderBy(g=>g.Key.Periodo).ThenBy(g=>g.Key.Moneda))rows.Add(new(){{"Periodo",(agrupacion=="Mes"?g.Key.Periodo.ToString("MM/yyyy"):g.Key.Periodo.ToString("dd/MM/yyyy"))+" · "+g.Key.Moneda},{"Documentos",g.Sum(x=>x.Documentos)},{"Base",g.Sum(x=>x.Base)},{"Iva",g.Sum(x=>x.Iva)},{"TotalFacturado",g.Sum(x=>x.Total)},{"NotasCredito",g.Sum(x=>x.Nota)},{"VentaNeta",g.Sum(x=>x.Total-x.Nota)},{"TotalCompras",g.Sum(x=>x.Total)}});
  string Sum(Func<(DateOnly Fecha,string Moneda,decimal Base,decimal Iva,decimal Total,decimal Nota,int Documentos),decimal> fn)=>values.Count==0?"0.00":string.Join(" | ",values.GroupBy(x=>x.Moneda).OrderBy(g=>g.Key).Select(g=>g.Key+" "+g.Sum(fn).ToString("0.00",Inv)));
  p["TotalBase"]=Sum(x=>x.Base);p["TotalIva"]=Sum(x=>x.Iva);p["TotalFacturado"]=p["TotalCompras"]=Sum(x=>x.Total);p["TotalNotasCredito"]=Sum(x=>x.Nota);p["TotalVentaNeta"]=Sum(x=>x.Total-x.Nota);p["Periodo"]="Rango seleccionado";p["FechaReferencia"]=desde.ToString("dd/MM/yyyy");p["Agrupacion"]=agrupacion;p["Moneda"]="Totales separados por moneda";p["Cliente"]=p["Proveedor"]=p["Vendedor"]=p["UsuarioRegistro"]="Todos";p["Criterio"]=formato=="ResumenVentas"?"Facturas vigentes y notas de crédito por sus respectivas fechas":"Fecha de factura; excluye compras con asiento anulado";p["Observaciones"]="Cada moneda se presenta por separado. No se suman ni convierten monedas distintas. La semana comienza el lunes. No representa cobros ni pagos.";
 }
}
