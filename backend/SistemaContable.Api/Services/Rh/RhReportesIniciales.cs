using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
namespace SistemaContable.Api.Services.Rh;
public static class RhReportesIniciales{
 public static async Task Crear(ApplicationDbContext db,IConfiguration config,CancellationToken ct=default){
  var raiz=Path.GetFullPath(config["Reportes:Directorio"]??"Reportes");if(!File.Exists(Path.Combine(raiz,"Plantillas","BaseVertical.frx")))return;
  var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=true};
  foreach(var empresa in await db.Empresas.AsNoTracking().Where(x=>x.Activa).Select(x=>new{x.Id,x.Nombre}).ToListAsync(ct)){
   var folder=Reportes.CarpetasReportes.Empresa(raiz,empresa.Id);
   if(folder==null){var nombre=string.Concat(empresa.Nombre.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c)).Trim().Trim('.');if(nombre.Length==0)nombre="Empresa";if(nombre.Length>100)nombre=nombre[..100];folder=Path.Combine(raiz,"Empresas",nombre);if(Directory.Exists(folder))folder+="_"+empresa.Id.ToString("N")[..8];Directory.CreateDirectory(folder);await File.WriteAllTextAsync(Path.Combine(folder,"Empresa.json"),JsonSerializer.Serialize(new{Id=empresa.Id,Nombre=empresa.Nombre},json),ct);}
   var boletaBase=Path.Combine(raiz,"Originales","Recursos Humanos","BoletaPago.frx");
   var boletaEmpresa=Path.Combine(folder,"Recursos Humanos","BoletaPago.frx");
   if(File.Exists(boletaBase)&&!File.Exists(boletaEmpresa)){Directory.CreateDirectory(Path.GetDirectoryName(boletaEmpresa)!);File.Copy(boletaBase,boletaEmpresa,false);}
   var marker=Path.Combine(folder,"RhReportesInicializados.json");if(File.Exists(marker))continue;
   var path=Path.Combine(folder,"Catalogo.json");List<EntradaCatalogoReporte> catalogo;try{catalogo=File.Exists(path)?JsonSerializer.Deserialize<List<EntradaCatalogoReporte>>(await File.ReadAllTextAsync(path,ct),json)??[]:[];}catch(JsonException){continue;}
   var definiciones=new[]{
    ("RhPersonal","Personal y puestos","SELECT e.Codigo,e.Nombre,p.Nombre AS Puesto,d.Nombre AS Departamento,e.FechaIngreso,e.FechaBaja FROM RhEmpleados e INNER JOIN RhPuestos p ON p.Id=e.PuestoId AND p.EmpresaId=e.EmpresaId INNER JOIN RhDepartamentos d ON d.Id=p.DepartamentoId AND d.EmpresaId=p.EmpresaId ORDER BY e.Nombre",new[]{"Codigo","Nombre","Puesto","Departamento","FechaIngreso","FechaBaja"}),
    ("RhVacaciones","Vacaciones y permisos","SELECT e.Nombre,s.Tipo,s.Desde,s.Hasta,s.Dias,s.Estado FROM RhSolicitudes s INNER JOIN RhEmpleados e ON e.Id=s.EmpleadoId AND e.EmpresaId=s.EmpresaId ORDER BY s.Desde DESC",new[]{"Nombre","Tipo","Desde","Hasta","Dias","Estado"}),
    ("RhAsistencia","Asistencia de empleados","SELECT e.Nombre,a.Fecha,a.Entrada,a.Salida,a.DescansoMinutos FROM RhAsistencias a INNER JOIN RhEmpleados e ON e.Id=a.EmpleadoId AND e.EmpresaId=a.EmpresaId ORDER BY a.Fecha DESC",new[]{"Nombre","Fecha","Entrada","Salida","DescansoMinutos"}),
    ("RhNomina","Detalle de nómina","SELECT n.Nombre AS Nomina,d.NombreEmpleado,d.Sueldo,d.Bonificacion,d.Extras,d.IgssLaboral,d.Isr,d.Descuentos,d.Neto FROM RhNominaDetalles d INNER JOIN RhNominas n ON n.Id=d.NominaId AND n.EmpresaId=d.EmpresaId WHERE n.Estado <> 'Anulada' ORDER BY n.Desde DESC,d.NombreEmpleado",new[]{"Nomina","NombreEmpleado","Sueldo","Bonificacion","Extras","IgssLaboral","Isr","Descuentos","Neto"})
   };
   var controller=new ReportesController(db,config);Directory.CreateDirectory(Path.Combine(folder,"Recursos Humanos"));
   foreach(var (id,nombre,sql,columnas) in definiciones){if(catalogo.Any(x=>x.Id.Equals(id,StringComparison.OrdinalIgnoreCase)))continue;var e=new EntradaCatalogoReporte(id,nombre,"Recursos Humanos",id+".frx","Sql",true,sql,"Datos",[],[]);var table=new DataTable("Datos");foreach(var col in columnas)table.Columns.Add(col,typeof(string));var formato=Path.Combine(folder,e.Modulo,e.Archivo);if(!File.Exists(formato))await File.WriteAllBytesAsync(formato,controller.CrearFormatoInicial(e,table),ct);catalogo.Add(e);}
   var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";await File.WriteAllTextAsync(temp,JsonSerializer.Serialize(catalogo,json),ct);File.Move(temp,path,true);await File.WriteAllTextAsync(marker,JsonSerializer.Serialize(new{Version=1,FechaUtc=DateTimeOffset.UtcNow},json),ct);
  }
 }
}
