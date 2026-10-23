namespace SistemaContable.Api.Services.Rh;
public static class NominaGuatemala{
 // DateOnly aplica el calendario gregoriano: incluye el 29 de febrero cuando corresponde.
 public static int DiasCalendario(DateOnly desde,DateOnly hasta)=>Math.Max(0,hasta.DayNumber-desde.DayNumber+1);
 public static int DiasPago(DateOnly desde,DateOnly hasta){
  if(hasta<desde)return 0;
  var mismoMes=desde.Year==hasta.Year&&desde.Month==hasta.Month;
  var ultimoDia=hasta.Day==DateTime.DaysInMonth(hasta.Year,hasta.Month);
  if(mismoMes&&ultimoDia&&desde.Day==1)return 30;
  if(mismoMes&&ultimoDia&&desde.Day==16)return 15;
  return Math.Min(30,DiasCalendario(desde,hasta));
 }
 public static decimal Moneda(decimal n)=>decimal.Round(n,2,MidpointRounding.AwayFromZero);
 public static decimal IsrAnual(decimal ingresosGravados,decimal igss,decimal otrasDeducciones,int anio){
  if(anio!=2026)throw new ArgumentException("La tabla ISR automática disponible corresponde a 2026. Configura y valida la normativa del ejercicio antes de calcular otro año.");
  if(ingresosGravados<0||igss<0||otrasDeducciones<0)throw new ArgumentException("Proyección anual inválida.");
  var imponible=Math.Max(0,ingresosGravados-igss-51024m-otrasDeducciones);
  return Moneda(imponible<=300000m?imponible*.05m:15000m+(imponible-300000m)*.07m);
 }
 public static decimal Prestacion(decimal promedioOrdinario,decimal dias){if(promedioOrdinario<0||dias<0||dias>366)throw new ArgumentException("Revisa el promedio ordinario y los días de servicio de la prestación.");return Moneda(promedioOrdinario*Math.Min(1,dias/365m));}
 public static decimal Cuota(decimal importe,decimal tasa)=>Moneda(importe*tasa/100m);
}
