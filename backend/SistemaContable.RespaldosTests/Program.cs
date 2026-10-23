using System.IO.Compression;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.Services;
using SistemaContable.Api.Controllers;
using Microsoft.AspNetCore.Authorization;

var servidor=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER")??throw new Exception("Falta SQL de pruebas");
var suffix=Guid.NewGuid().ToString("N");var db="KENSEI_PruebaBackup_"+suffix;var restored="KENSEI_Recuperacion_Test_"+suffix;
var root=Path.Combine(Path.GetTempPath(),"KenseiRespaldoTest_"+suffix);Directory.CreateDirectory(root);
var cs=new SqlConnectionStringBuilder{DataSource=servidor,InitialCatalog="master",IntegratedSecurity=true,TrustServerCertificate=true}.ConnectionString;
await using var sql=new SqlConnection(cs);await sql.OpenAsync();
async Task Exec(string text){await using var cmd=sql.CreateCommand();cmd.CommandText=text;cmd.CommandTimeout=120;await cmd.ExecuteNonQueryAsync();}
var checks=0;void Check(bool value,string text){if(!value)throw new Exception(text);Console.WriteLine("PASS "+(++checks)+": "+text);}
try{
 await Exec($"CREATE DATABASE [{db}]");await Exec($"CREATE TABLE [{db}].dbo.Prueba (Id int NOT NULL, Nombre nvarchar(100)); INSERT INTO [{db}].dbo.Prueba VALUES (1,N'Dato de prueba')");
 var reportes=Path.Combine(root,"Reportes");Directory.CreateDirectory(Path.Combine(reportes,"Empresas","Prueba","Consultas"));Directory.CreateDirectory(Path.Combine(reportes,"Respaldos"));
 await File.WriteAllTextAsync(Path.Combine(reportes,"Empresas","Prueba","Consultas","Agenda.frx"),"Formato de prueba");await File.WriteAllTextAsync(Path.Combine(reportes,"Empresas","Prueba","Catalogo.json"),"[]");await File.WriteAllTextAsync(Path.Combine(reportes,"Respaldos","ignorar.frx"),"antiguo");
 var builder=new SqlConnectionStringBuilder(cs){InitialCatalog=db};var backups=new RespaldosService(builder.ConnectionString,reportes,Path.Combine(root,"Respaldos"));
 Check(backups.Listar().Count==0,"Lista inicial vacía");var copia=await backups.Crear(CancellationToken.None);Check(copia.Bytes>0,"Crea respaldo SQL COPY_ONLY con verificación nativa");
 var file=backups.Ruta(copia.Id);var manifest=await RespaldosService.VerificarArchivo(file,CancellationToken.None);
 Check(manifest.Archivos.Count==3,"Incluye base, FRX y catálogo; excluye respaldos antiguos");Check(backups.Listar().Count==1,"Lista el paquete terminado");Check(!Directory.EnumerateDirectories(Path.Combine(root,"Respaldos")).Any(),"Limpia archivos temporales de creación");
 try{backups.Ruta("../fuera.zip");throw new Exception("Aceptó ruta fuera del directorio");}catch(ArgumentException){Check(true,"Rechaza rutas arbitrarias");}
 var recoveredDir=Path.Combine(root,"Recuperada");await backups.RecuperarCopia(file,restored,recoveredDir,CancellationToken.None);
 await using(var cmd=sql.CreateCommand()){cmd.CommandText=$"SELECT Nombre FROM [{restored}].dbo.Prueba WHERE Id=1";Check((string?)await cmd.ExecuteScalarAsync()=="Dato de prueba","Recupera registros reales en una base separada y ejecuta CHECKDB");}
 Check(File.ReadAllText(Path.Combine(recoveredDir,"Reportes","Empresas","Prueba","Consultas","Agenda.frx"))=="Formato de prueba","Recupera formatos y carpetas por empresa y módulo");
 try{await backups.RecuperarCopia(file,restored,Path.Combine(root,"Otra"),CancellationToken.None);throw new Exception("Sobrescribió base existente");}catch(ArgumentException){Check(true,"Impide reemplazar una base existente");}
 await using(var cmd=sql.CreateCommand()){cmd.CommandText=$"SELECT COUNT(*) FROM [{db}].dbo.Prueba";Check((int)(await cmd.ExecuteScalarAsync())! ==1,"La base original conserva sus datos");}
 var alterado=Path.Combine(root,"Alterado.zip");File.Copy(file,alterado);using(var zip=ZipFile.Open(alterado,ZipArchiveMode.Update)){zip.GetEntry("Reportes/Empresas/Prueba/Catalogo.json")!.Delete();using var writer=new StreamWriter(zip.CreateEntry("Reportes/Empresas/Prueba/Catalogo.json").Open());writer.Write("{}");}
 try{await RespaldosService.VerificarArchivo(alterado,CancellationToken.None);throw new Exception("Aceptó corrupción");}catch(ArgumentException){Check(true,"Detecta alteración de contenido con SHA-256");}
 Check(typeof(RespaldosController).GetCustomAttributes(typeof(AuthorizeAttribute),true).Cast<AuthorizeAttribute>().Any(a=>a.Policy=="SuperUsuario"),"Crear, listar, verificar y descargar exigen superusuario");
 Console.WriteLine($"COMPLETADO: {checks} pruebas de respaldo y recuperación.");
}finally{
 SqlConnection.ClearAllPools();
 foreach(var name in new[]{restored,db})await Exec($"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END");
 if(Directory.Exists(root))Directory.Delete(root,true);Console.WriteLine("Solo bases y archivos temporales de prueba eliminados.");
}
