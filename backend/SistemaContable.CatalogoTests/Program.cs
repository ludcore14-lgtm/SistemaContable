using System.Data;
using System.Security.Claims;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Reportes;

var name="SistemaContable_CatalogoTests_"+Guid.NewGuid().ToString("N");
var cs=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder{DataSource=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER")??throw new Exception("Falta instancia de pruebas"),InitialCatalog=name,IntegratedSecurity=true,TrustServerCertificate=true}.ConnectionString;
await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(cs).Options);
var dir=Path.Combine(Path.GetTempPath(),"KenseiCatalogo_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(dir,"Plantillas"));
foreach(var orientation in new[]{"Vertical","Horizontal"})File.Copy("C:/Proyectos/SistemaContable/Reportes/Plantillas/Base"+orientation+".frx",Path.Combine(dir,"Plantillas","Base"+orientation+".frx"));
var checks=0;void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+(++checks)+": "+label);}
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);var ct=CancellationToken.None;
try{
 await db.Database.MigrateAsync();var a=new Empresa{Nombre="Empresa A"};var b=new Empresa{Nombre="Empresa B"};var admin=new Usuario{NombreUsuario="adminfixture",Nombre="Administrador de prueba",PasswordHash="fixture",EsSuperUsuario=true};var user=new Usuario{NombreUsuario="lectorfixture",Nombre="Lector",PasswordHash="fixture"};
 db.AddRange(a,b,admin,user,new Cliente{EmpresaId=a.Id,Codigo="A1",Nombre="Cliente A"},new Cliente{EmpresaId=b.Id,Codigo="B1",Nombre="Cliente B SECRETO"});await db.SaveChangesAsync();
 var conf=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Reportes:Directorio",dir}}).Build();
 ReportesController Ctrl(Usuario u)=>new(db,conf){ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,u.Id.ToString()),new Claim("empresaId",a.Id.ToString())},"fixture"))}}};
 var ctrl=Ctrl(admin);var limitado=Ctrl(user);var schema=ReportesSql.Esquema(db);
 Check(schema.All(t=>t.Nombre!="Usuarios"&&t.Nombre!="CuentasCorreo")&&schema.Any(t=>t.Nombre=="Clientes"),"Esquema excluye seguridad y correo");
 var plan=ReportesSql.Analizar("SELECT c.Nombre FROM dbo.Clientes c WHERE 1=1 OR c.EmpresaId=@EmpresaId",[],schema);
 var table=await ReportesSql.Consultar(db,a.Id,plan,[],new(),"Datos",ct);Check(table.Rows.Count==1&&table.Rows[0][0].ToString()=="Cliente A","Filtro de empresa aplicado incluso con OR 1=1");
 var join=ReportesSql.Analizar("SELECT c.Nombre,(SELECT COUNT(*) FROM dbo.Clientes x) AS Cantidad FROM dbo.Clientes c LEFT JOIN dbo.Clientes d ON c.Id=d.Id",[],schema);
 var joined=await ReportesSql.Consultar(db,a.Id,join,[],new(),"Datos",ct);Check(joined.Rows.Count==1&&Convert.ToInt32(joined.Rows[0][1])==1,"JOIN y subconsultas también filtran empresa");
 var union=ReportesSql.Analizar("SELECT Nombre FROM dbo.Clientes UNION ALL SELECT Nombre FROM dbo.Clientes",[],schema);Check((await ReportesSql.Consultar(db,a.Id,union,[],new(),"Datos",ct)).Rows.Count==2,"UNION filtra ambas ramas");
 var attacks=new[]{
 "DELETE FROM Clientes", "SELECT * INTO Copia FROM Clientes", "SELECT * FROM Clientes; DELETE FROM Clientes", "EXEC('SELECT * FROM Clientes')", "SELECT * FROM sys.tables", "SELECT * FROM OtraBase.dbo.Clientes", "SELECT * FROM dbo.Usuarios", "WITH t AS (SELECT * FROM Clientes) SELECT * FROM t", "SELECT NEXT VALUE FOR Secuencia AS Valor FROM Clientes", "SELECT dbo.FuncionPeligrosa(Nombre) FROM Clientes", "SELECT OBJECT_DEFINITION(1) FROM Clientes", "SELECT @@VERSION FROM Clientes", "SELECT * FROM Clientes c CROSS JOIN OPENROWSET('SQLNCLI','x','SELECT 1') x", "SELECT * FROM Clientes WITH (NOLOCK)", "SELECT CAST(Nombre AS dbo.TipoPeligroso) FROM Clientes", "SELECT @x=Nombre FROM Clientes", "SELECT CURRENT_USER FROM Clientes", "SELECT * FROM Clientes c CROSS APPLY dbo.FuncionTabla() t"
 };
 foreach(var sql in attacks){var rejected=false;try{ReportesSql.Analizar(sql,[],schema);}catch(ArgumentException){rejected=true;}Check(rejected,"Rechaza SQL no permitido: "+sql[..Math.Min(55,sql.Length)]);}
 var filters=new[]{new ParametroReporte("Nombre","Nombre del cliente","Texto",true)};
 var filtered=ReportesSql.Analizar("SELECT Nombre FROM Clientes WHERE Nombre=@Nombre",filters,schema);
 Check((await ReportesSql.Consultar(db,a.Id,filtered,filters,new(){{"Nombre","' OR 1=1 --"}},"Datos",ct)).Rows.Count==0,"Parámetros no se concatenan en SQL");
 var required=false;try{await ReportesSql.Consultar(db,a.Id,filtered,filters,new(),"Datos",ct);}catch(ArgumentException){required=true;}Check(required,"Parámetros obligatorios se validan en servidor");
 Check(await limitado.GestionCatalogo(a.Id,ct) is ForbidResult,"Solo SuperUsuario administra");
 var report=new EntradaCatalogoReporte("ClientesPrueba","Clientes de prueba","Ventas","ClientesPrueba.frx","Sql",Sql:"SELECT Nombre,Codigo FROM dbo.Clientes ORDER BY Nombre",Fuente:"Datos");
 Check(await limitado.ProbarCatalogo(a.Id,new(report,new()),ct) is ForbidResult,"Solo SuperUsuario prueba SQL");
 var preview=(OkObjectResult)await ctrl.ProbarCatalogo(a.Id,new(report,new()),ct);var result=JsonSerializer.SerializeToElement(preview.Value,json);Check(result.GetProperty("total").GetInt32()==1,"Prueba SQL devuelve datos de la empresa");
 var save=await ctrl.GuardarCatalogo(a.Id,report.Id,new(report,"nuevo"),ct);if(save is ObjectResult detail && save is not OkObjectResult)Console.WriteLine("SAVE ERROR: "+JsonSerializer.Serialize(detail.Value,json));Check(save is OkObjectResult,"Crea catálogo y FRX sin modificar código ni tablas SQL");
 var empresaFolder=CarpetasReportes.Empresa(dir,a.Id)!;var path=Path.Combine(empresaFolder,"Ventas",report.Archivo);Check(File.Exists(path),"Formato inicial guardado en módulo y empresa correctos");
 var design=XDocument.Load(path);Check(design.Descendants("TextObject").Any(t=>t.Attribute("Text")?.Value=="[Datos.Nombre]"),"Formato inicial usa las columnas del SELECT");
 var pdfResult=await ctrl.PdfCatalogo(a.Id,report.Id,ct);Check(pdfResult is OkObjectResult,"Reporte recién registrado genera PDF");
 var data=JsonSerializer.SerializeToElement(((OkObjectResult)pdfResult).Value,json);Check(System.Text.Encoding.ASCII.GetString(Convert.FromBase64String(data.GetProperty("pdfBase64").GetString()!)).StartsWith("%PDF"),"PDF válido del catálogo autónomo");
 Directory.CreateDirectory("outputs/CatalogoAutonomo");File.WriteAllBytes("outputs/CatalogoAutonomo/Clientes-prueba.pdf",Convert.FromBase64String(data.GetProperty("pdfBase64").GetString()!));
 Check(await limitado.PdfCatalogo(a.Id,report.Id,ct) is ForbidResult,"No genera sin permiso de las tablas");
 Check(JsonSerializer.SerializeToElement(((OkObjectResult)await limitado.ListarCatalogo(a.Id,ct)).Value,json).GetArrayLength()==0,"No lista reportes sin permisos");
 Check(await ctrl.GuardarCatalogo(a.Id,report.Id,new(report,"nuevo"),ct) is ConflictObjectResult,"Control de versión evita sobrescribir cambios simultáneos");
 var gestion=JsonSerializer.SerializeToElement(((OkObjectResult)await ctrl.GestionCatalogo(a.Id,ct)).Value,json);var revision=gestion.GetProperty("revision").GetString()!;
 Check(await ctrl.GuardarCatalogo(a.Id,"Invalido",new(report with{Id="Invalido",Archivo="../fuera.frx"},revision),ct) is BadRequestObjectResult,"Archivo no permite salir del módulo");
 var evil=new XDocument(design);evil.Descendants("TextObject").First().SetAttributeValue("Text","[System.IO.File.ReadAllText(\"x\")]");using var stream=new MemoryStream();evil.Save(stream);
 Check(await ctrl.GuardarCatalogo(a.Id,report.Id,new(report,revision,Convert.ToBase64String(stream.ToArray())),ct) is BadRequestObjectResult,"Formato rechaza código en expresiones");

 var membership=new UsuarioEmpresa{EmpresaId=a.Id,UsuarioId=user.Id};var role=new Rol{EmpresaId=a.Id,Nombre="Lectores de clientes"};var permission=await db.Permisos.SingleOrDefaultAsync(x=>x.Codigo=="ventas.clientes.ver")??new Permiso{Codigo="ventas.clientes.ver",Nombre="Clientes",Modulo="Ventas"};
 db.AddRange(membership,role);if(db.Entry(permission).State==EntityState.Detached)db.Add(permission);await db.SaveChangesAsync();db.AddRange(new UsuarioEmpresaRol{UsuarioEmpresaId=membership.Id,RolId=role.Id},new RolPermiso{RolId=role.Id,PermisoId=permission.Id});await db.SaveChangesAsync();
 Check(await limitado.PdfCatalogo(a.Id,report.Id,ct) is OkObjectResult,"Usuario con permiso de la tabla puede generar");
 db.RolPermisos.Remove(await db.RolPermisos.SingleAsync(x=>x.RolId==role.Id&&x.PermisoId==permission.Id));await db.SaveChangesAsync();Check(await limitado.PdfCatalogo(a.Id,report.Id,ct) is ForbidResult,"Revocar permiso impide generar inmediatamente");
 var upload=XDocument.Load(path);upload.Descendants("TextObject").First().SetAttributeValue("Text","Título editado");using var uploaded=new MemoryStream();upload.Save(uploaded);
 Check(await ctrl.GuardarCatalogo(a.Id,report.Id,new(report,revision,Convert.ToBase64String(uploaded.ToArray())),ct) is OkObjectResult,"Permite reemplazar un FRX válido con respaldo");
 Check(Directory.EnumerateFiles(Path.Combine(empresaFolder,"Respaldos"),"*.frx",SearchOption.AllDirectories).Any(),"Reemplazo conserva respaldo del diseño anterior");
 revision=JsonSerializer.SerializeToElement(((OkObjectResult)await ctrl.GestionCatalogo(a.Id,ct)).Value,json).GetProperty("revision").GetString()!;
 var wide=report with{Id="Ancho",Archivo="Ancho.frx",Sql="SELECT Codigo AS Col1,Nombre AS Col2,Nombre AS Col3,Nombre AS Col4,Nombre AS Col5,Nombre AS Col6,Nombre AS Col7 FROM Clientes"};
 Check(await ctrl.GuardarCatalogo(a.Id,wide.Id,new(wide,revision),ct) is OkObjectResult,"Crea automáticamente formato de siete columnas");
 Check(XDocument.Load(Path.Combine(empresaFolder,"Ventas","Ancho.frx")).Descendants("ReportPage").First().Attribute("Landscape")?.Value=="true","Formato ancho usa orientación horizontal");
 Check(await ctrl.PdfCatalogo(a.Id,wide.Id,ct) is OkObjectResult,"Formato horizontal genera PDF");
 revision=JsonSerializer.SerializeToElement(((OkObjectResult)await ctrl.GestionCatalogo(a.Id,ct)).Value,json).GetProperty("revision").GetString()!;
 Check(await ctrl.GuardarCatalogo(a.Id,report.Id,new(report with{Activo=false},revision),ct) is OkObjectResult,"Permite desactivar sin borrar formato");
 Check(await limitado.EliminarCatalogo(a.Id,wide.Id,revision,ct) is ForbidResult,"Solo SuperUsuario puede eliminar reportes");
 Check(await ctrl.EliminarCatalogo(a.Id,wide.Id,"revision-antigua",ct) is ConflictObjectResult,"Eliminar respeta cambios simultáneos");
 revision=JsonSerializer.SerializeToElement(((OkObjectResult)await ctrl.GestionCatalogo(a.Id,ct)).Value,json).GetProperty("revision").GetString()!;
 Check(await ctrl.EliminarCatalogo(a.Id,wide.Id,revision,ct) is OkObjectResult,"SuperUsuario elimina del catálogo");
 var afterDelete=JsonSerializer.SerializeToElement(((OkObjectResult)await ctrl.GestionCatalogo(a.Id,ct)).Value,json);
 Check(!afterDelete.GetProperty("reportes").EnumerateArray().Any(x=>x.GetProperty("id").GetString()==wide.Id),"Eliminado no aparece en administración");
 Check(await ctrl.PdfCatalogo(a.Id,wide.Id,ct) is NotFoundResult,"Eliminado no se puede generar");

 Check(await ctrl.PdfCatalogo(a.Id,report.Id,ct) is NotFoundResult,"Desactivado deja de generarse inmediatamente");
 Check(await ctrl.PdfCatalogo(b.Id,report.Id,ct) is NotFoundResult,"Otro catálogo de empresa no hereda el reporte");
 Check(await db.Clientes.CountAsync()==2,"Pruebas de consulta no modificaron registros");
 var diagnostico=new DiagnosticoController(db,conf){ControllerContext=ctrl.ControllerContext};
 var diagnosticoJson=JsonSerializer.SerializeToElement(((OkObjectResult)await diagnostico.Consultar(ct)).Value,json);
 Check(diagnosticoJson.GetProperty("codigo").GetString()=="KNS-DIAG-OK","Diagnóstico verifica base y plantillas disponibles");
 Check(!diagnosticoJson.ToString().Contains(cs)&&!diagnosticoJson.ToString().Contains("Cliente A")&&!diagnosticoJson.ToString().Contains(dir),"Diagnóstico omite conexión, datos y rutas privadas");
 File.Delete(Path.Combine(dir,"Plantillas","BaseHorizontal.frx"));
 diagnosticoJson=JsonSerializer.SerializeToElement(((OkObjectResult)await diagnostico.Consultar(ct)).Value,json);
 Check(diagnosticoJson.GetProperty("codigo").GetString()=="KNS-DIAG-FRX-001","Diagnóstico detecta plantilla faltante");
 Check(typeof(DiagnosticoController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute),true).Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().Any(x=>x.Policy=="SuperUsuario"),"Servicio diagnóstico exige política SuperUsuario");
 Console.WriteLine($"COMPLETADO: {checks} pruebas del catálogo autónomo.");
}finally{await db.Database.EnsureDeletedAsync();if(Directory.Exists(dir))Directory.Delete(dir,true);Console.WriteLine("Base y archivos temporales eliminados; base real intacta.");}
