using System.Text.Json;
namespace SistemaContable.Api.Services.Reportes;
public static class CarpetasReportes
{
 public sealed record EmpresaReporte(Guid Id,string Nombre);
 public static string? Empresa(string raiz,Guid id){
  var empresas=Path.Combine(raiz,"Empresas");if(!Directory.Exists(empresas))return null;
  string? encontrada=null;
  foreach(var carpeta in Directory.EnumerateDirectories(empresas)){
   if((File.GetAttributes(carpeta)&FileAttributes.ReparsePoint)!=0)continue;
   var archivo=Path.Combine(carpeta,"Empresa.json");if(!File.Exists(archivo))continue;
   var vinculo=JsonSerializer.Deserialize<EmpresaReporte>(File.ReadAllText(archivo),new JsonSerializerOptions{PropertyNameCaseInsensitive=true});
   if(vinculo?.Id!=id)continue;
   if(encontrada!=null)throw new InvalidOperationException("Hay dos carpetas de reportes vinculadas a la misma empresa. Revisa la configuración.");
   encontrada=carpeta;
  }
  return encontrada;
 }
 public static string Recetario(string raiz,Guid id,bool termico=false){
  var archivo=termico?"TratamientoTermico.frx":"Recetario.frx";
  var empresa=Empresa(raiz,id);var propia=empresa==null?null:Path.Combine(empresa,"Consultas",archivo);
  return propia!=null&&File.Exists(propia)?propia:Path.Combine(raiz,"Originales","Consultas",archivo);
 }
}
