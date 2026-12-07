using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Services.Seguridad;

using var rsa = RSA.Create(3072); using var ajena = RSA.Create(3072);
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Licencias:ClavePublicaPem"] = rsa.ExportSubjectPublicKeyInfoPem() }).Build();
var checks = 0;
void Check(bool ok, string texto) { if (!ok) throw new Exception(texto); Console.WriteLine($"PASS {++checks}: {texto}"); }
void Rechaza(Action a, string texto) { try { a(); } catch (ArgumentException) { Check(true, texto); return; } throw new Exception(texto); }
var empresa = Guid.NewGuid(); var hermana = Guid.NewGuid(); var hoy = PoliticaLicencia.Hoy;
var c = new ContratoLicencia(1,Guid.NewGuid(),empresa,1,"mensual",hoy.AddDays(-10),hoy.AddDays(20),10,["contabilidad","rh"]);
var firmado = PoliticaLicencia.Firmar(c, rsa);
Check(PoliticaLicencia.Verificar(firmado, rsa.ExportSubjectPublicKeyInfoPem()).EmpresaId == empresa,"Firma valida conserva la empresa");
Rechaza(() => PoliticaLicencia.Verificar(firmado, ajena.ExportSubjectPublicKeyInfoPem()),"Rechaza emisor ajeno");
Rechaza(() => PoliticaLicencia.Verificar(firmado with { Contenido = Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(c with {UsuariosActivos=150},PoliticaLicencia.Json)) },rsa.ExportSubjectPublicKeyInfoPem()),"Rechaza manipulacion del cupo");
Rechaza(() => PoliticaLicencia.Validar(c with {UsuariosActivos=11}),"Rechaza cupo desconocido");
Rechaza(() => PoliticaLicencia.Validar(c with {Modulos=["rh","rh"]}),"Rechaza modulos repetidos");
Check(PoliticaLicencia.Estado(c,c.Hasta)=="vigente","Vigente durante todo el vencimiento");
Check(PoliticaLicencia.Estado(c,c.Hasta.AddDays(1))=="gracia","Un dia de gracia");
Check(PoliticaLicencia.Estado(c,c.Hasta.AddDays(2))=="solo_consulta","Solo consulta tras la gracia");
Check(PoliticaLicencia.Aviso(c,c.Hasta.AddDays(-16))==null,"Sin aviso prematuro");
Check(PoliticaLicencia.Aviso(c,c.Hasta.AddDays(-15))!.Contains("15"),"Aviso 15 dias antes");
Check(PoliticaLicencia.Aviso(c,c.Hasta.AddDays(-7))!.Contains("7"),"Aviso 7 dias antes");
Check(PoliticaLicencia.Permite(c,"contabilidad")&&!PoliticaLicencia.Permite(c,"consultas"),"Modulos independientes");
var nombre = "Kensei_Licencias_Test_"+Guid.NewGuid().ToString("N");
var conn = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder { DataSource=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER")??@"(localdb)\MSSQLLocalDB", InitialCatalog=nombre, IntegratedSecurity=true, TrustServerCertificate=true }.ConnectionString;
var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(conn).Options;
await using var db = new ApplicationDbContext(options,config);
var builder=WebApplication.CreateBuilder(args);builder.Logging.ClearProviders();builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("KENSEI_LICENCIAS_PREVIEW")=="1"?"http://127.0.0.1:15039":"http://127.0.0.1:0");builder.Configuration.AddConfiguration(config);
var jwtKey=Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(conn));builder.Services.AddApplicationServices();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<JwtSettings>>(Microsoft.Extensions.Options.Options.Create(new JwtSettings {Key=jwtKey,Issuer="test",Audience="test",ExpirationMinutes=10}));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>o.TokenValidationParameters=new TokenValidationParameters {ValidateIssuer=true,ValidIssuer="test",ValidateAudience=true,ValidAudience="test",ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),ValidateLifetime=true});
builder.Services.AddAuthorization(o=>o.AddPolicy("SuperUsuario",p=>p.RequireAuthenticatedUser().RequireClaim("esSuperUsuario","true")));
builder.Services.AddScoped<AccesoAplicacionFilter>();builder.Services.AddScoped<LicenciaAplicacionFilter>();
builder.Services.AddControllers(o=>{o.Filters.AddService<AccesoAplicacionFilter>();o.Filters.AddService<LicenciaAplicacionFilter>();}).AddApplicationPart(typeof(AuthController).Assembly);
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();
if(Environment.GetEnvironmentVariable("KENSEI_LICENCIAS_PREVIEW")=="1") {
 var archivos = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Environment.GetEnvironmentVariable("KENSEI_PREVIEW_WEB")!);
 app.UseDefaultFiles(new DefaultFilesOptions{FileProvider=archivos});app.UseStaticFiles(new StaticFileOptions{FileProvider=archivos});
 app.MapFallback(()=>Results.File(Path.Combine(archivos.Root,"index.html"),"text/html"));
}
try {
 await db.Database.MigrateAsync();
 db.Empresas.AddRange(new Empresa{Id=empresa,Nombre="Empresa ficticia A"},new Empresa{Id=hermana,Nombre="Empresa ficticia B"}); await db.SaveChangesAsync();
 var pass=Environment.GetEnvironmentVariable("KENSEI_LICENCIAS_PREVIEW")=="1"?"RevisionTemporal!2026":Guid.NewGuid().ToString("N")+"A!";var hash=new PasswordService().HashPassword(pass);
 var admin=new Usuario{EmpresaId=empresa,Nombre="Admin",NombreUsuario="admin",PasswordHash=hash,EsSuperUsuario=true};
 db.Usuarios.Add(admin);db.UsuarioEmpresas.Add(new UsuarioEmpresa {UsuarioId=admin.Id,EmpresaId=empresa}); await db.SaveChangesAsync();
 await app.StartAsync();var client=new HttpClient{BaseAddress=new Uri(app.Urls.Single())};
 var login=await client.PostAsJsonAsync("/api/auth/login",new {empresaId=empresa,nombreUsuario="admin",password=pass});login.EnsureSuccessStatusCode();var result=JsonSerializer.Deserialize<JsonElement>(await login.Content.ReadAsStringAsync());client.DefaultRequestHeaders.Authorization=new("Bearer",result.GetProperty("token").GetString());
 Check((await client.GetAsync($"/api/empresas/{empresa}/licencia")).IsSuccessStatusCode,"Estado accesible a la empresa");
 Check((await client.GetAsync($"/api/empresas/{hermana}/licencia")).StatusCode==HttpStatusCode.Forbidden,"No consulta licencia ajena");
 Check((await client.PostAsJsonAsync($"/api/empresas/{empresa}/licencia/activar",firmado)).IsSuccessStatusCode,"Activa licencia firmada");
 Check((await client.PostAsJsonAsync($"/api/empresas/{empresa}/licencia/activar",firmado)).StatusCode==HttpStatusCode.Conflict,"No retrocede revision");
 Check((await client.GetAsync($"/api/empresas/{empresa}/consultas")).StatusCode==HttpStatusCode.Forbidden,"Superusuario no evita licencia del modulo");
 Check((await client.GetAsync($"/api/empresas/{empresa}/cuentas-contables")).StatusCode!=HttpStatusCode.Forbidden,"Modulo contratado no bloqueado");
 for(int i=0;i<9;i++)db.Usuarios.Add(new Usuario{EmpresaId=empresa,Nombre="Ficticio",NombreUsuario="u"+i,PasswordHash=hash});await db.SaveChangesAsync();

 var portalEmpleado=new Usuario{EmpresaId=empresa,Nombre="Empleado portal",NombreUsuario="portal_empleado",PasswordHash=hash,TipoAcceso=TipoAccesoUsuario.Empleado};
 var portalEstudiante=new Usuario{EmpresaId=empresa,Nombre="Estudiante futuro",NombreUsuario="portal_estudiante",PasswordHash=hash,TipoAcceso=TipoAccesoUsuario.Estudiante};
 db.Usuarios.AddRange(portalEmpleado,portalEstudiante);await db.SaveChangesAsync();
 Check(!AccesoAutoservicio.ConsumeCupo(portalEmpleado)&&!AccesoAutoservicio.ConsumeCupo(portalEstudiante),"Autoservicio se crea aun con cupo de operadores lleno");
 Check(AccesoAutoservicio.Permite(TipoAccesoUsuario.Empleado,"rh.portal")&&AccesoAutoservicio.Permite(TipoAccesoUsuario.Empleado,"rh.jefe")&&!AccesoAutoservicio.Permite(TipoAccesoUsuario.Empleado,"rh.nomina.ver")&&!AccesoAutoservicio.Permite(TipoAccesoUsuario.Estudiante,"educacion.cobrar"),"Autoservicio no habilita operacion de nomina ni cobros");
 Check(!AccesoAutoservicio.ConsumeCupo(new Usuario{Nombre="Propietario",PasswordHash=hash,EsPropietario=true})&&AccesoAutoservicio.ConsumeCupo(new Usuario{Nombre="Operador",PasswordHash=hash}),"Propietario exento y operador contado");
 portalEmpleado.TipoAcceso=TipoAccesoUsuario.Operador;
 try{await db.SaveChangesAsync();throw new Exception("Conversion sin cupo");}catch(InvalidOperationException e)when(e.Message.Contains("cupo")){Check(true,"Convertir autoservicio a operador exige cupo");}
 db.Entry(portalEmpleado).State=EntityState.Detached;
 var estadoConPortales=await client.GetFromJsonAsync<JsonElement>($"/api/empresas/{empresa}/licencia");
 Check(await db.Usuarios.CountAsync(x=>x.EmpresaId==empresa&&x.Activo&&!x.EsPropietario&&x.TipoAcceso==TipoAccesoUsuario.Operador)==10,"Conteo conserva diez operadores con dos portales adicionales");

 var rolPortal=new Rol{EmpresaId=empresa,Nombre="Portal ficticio"};
 var permisoPortal=await db.Permisos.SingleOrDefaultAsync(x=>x.Codigo=="rh.portal");
 if(permisoPortal==null){permisoPortal=new Permiso{Codigo="rh.portal",Nombre="Portal RH",Modulo="rh"};db.Permisos.Add(permisoPortal);}
 var miembroPortal=new UsuarioEmpresa{UsuarioId=portalEmpleado.Id,EmpresaId=empresa};
 db.AddRange(rolPortal,miembroPortal,new UsuarioEmpresaRol{UsuarioEmpresaId=miembroPortal.Id,RolId=rolPortal.Id},new RolPermiso{RolId=rolPortal.Id,PermisoId=permisoPortal.Id});await db.SaveChangesAsync();
 var tokenPortal=new JwtTokenService(Microsoft.Extensions.Options.Options.Create(new JwtSettings{Key=jwtKey,Issuer="test",Audience="test",ExpirationMinutes=10})).GenerateToken(portalEmpleado,empresa,[],["rh.portal"]);
 using var clientePortal=new HttpClient{BaseAddress=client.BaseAddress};clientePortal.DefaultRequestHeaders.Authorization=new("Bearer",tokenPortal);
 Check((await clientePortal.GetAsync($"/api/empresas/{empresa}/rh/portal")).IsSuccessStatusCode,"Empleado conserva acceso al portal RH sin consumir cupo");
 Check((await clientePortal.GetAsync($"/api/empresas/{empresa}/cuentas-contables")).StatusCode==HttpStatusCode.Forbidden,"Portal no accede a contabilidad aunque el modulo esta contratado");
 var permisoOperativo=new Permiso{Codigo="prueba.operador",Nombre="Operacion ficticia",Modulo="prueba"};db.Permisos.Add(permisoOperativo);var asignacionOperativa=new RolPermiso{RolId=rolPortal.Id,PermisoId=permisoOperativo.Id};db.RolPermisos.Add(asignacionOperativa);await db.SaveChangesAsync();
 Check((await clientePortal.GetAsync($"/api/empresas/{empresa}/rh/portal")).StatusCode==HttpStatusCode.Forbidden,"Cambiar un rol a operativo bloquea autoservicio incluso con token anterior");

 var rolOperativo=new Rol{EmpresaId=empresa,Nombre="Operador ficticio"};db.AddRange(rolOperativo,new RolPermiso{RolId=rolOperativo.Id,PermisoId=permisoOperativo.Id});await db.SaveChangesAsync();
 var conversion=await client.PutAsJsonAsync($"/api/admin/usuarios/{portalEmpleado.Id}/empresas/{empresa}",new{activo=true,rolIds=new[]{rolOperativo.Id}});
 Check(conversion.StatusCode==HttpStatusCode.Conflict,"Asignar permisos ERP sin cupo devuelve conflicto y no concede acceso");
 Check(await db.Usuarios.AsNoTracking().Where(x=>x.Id==portalEmpleado.Id).Select(x=>x.TipoAcceso).SingleAsync()==TipoAccesoUsuario.Empleado,"Conversion fallida conserva tipo de autoservicio");
 db.RolPermisos.Remove(asignacionOperativa);await db.SaveChangesAsync();
 var tokenEstudiante=new JwtTokenService(Microsoft.Extensions.Options.Options.Create(new JwtSettings{Key=jwtKey,Issuer="test",Audience="test",ExpirationMinutes=10})).GenerateToken(portalEstudiante,empresa,[],["educacion.cobrar"]);
 using var clienteEstudiante=new HttpClient{BaseAddress=client.BaseAddress};clienteEstudiante.DefaultRequestHeaders.Authorization=new("Bearer",tokenEstudiante);
 Check((await clienteEstudiante.GetAsync($"/api/empresas/{empresa}/inicio")).StatusCode==HttpStatusCode.Forbidden,"Tipo estudiante reservado sin habilitar rutas futuras ni operacion ERP");
 var exceso=new Usuario{EmpresaId=empresa,Nombre="Exceso",NombreUsuario="exceso",PasswordHash=hash};db.Usuarios.Add(exceso);
 try {await db.SaveChangesAsync();throw new Exception("Cupo excedido");}catch(InvalidOperationException e)when(e.Message.Contains("cupo")){Check(true,"Impide usuario activo once en licencia diez");}db.Entry(exceso).State=EntityState.Detached;
 exceso.Activo=false;db.Usuarios.Add(exceso);await db.SaveChangesAsync();Check(true,"Usuario inactivo no consume cupo");
 exceso.Activo=true;try{await db.SaveChangesAsync();throw new Exception("Reactivo sin cupo");}catch(InvalidOperationException e)when(e.Message.Contains("cupo")){Check(true,"Reactivar tambien exige cupo");}db.ChangeTracker.Clear();
 var otro=new Usuario{EmpresaId=hermana,Nombre="Hermana",NombreUsuario="admin",PasswordHash=hash};db.Usuarios.Add(otro);await db.SaveChangesAsync();Check(true,"Cupo de A no afecta empresa B");
 var libre=await db.Usuarios.FirstAsync(x=>x.EmpresaId==empresa&&!x.EsSuperUsuario&&x.Activo&&x.TipoAcceso==TipoAccesoUsuario.Operador);libre.Activo=false;await db.SaveChangesAsync();
 await using(var a=new ApplicationDbContext(options,config))await using(var b=new ApplicationDbContext(options,config)){
  a.Usuarios.Add(new Usuario{EmpresaId=empresa,Nombre="ConcurrenteA",NombreUsuario="ca",PasswordHash=hash});b.Usuarios.Add(new Usuario{EmpresaId=empresa,Nombre="ConcurrenteB",NombreUsuario="cb",PasswordHash=hash});
  async Task<bool> Guardar(ApplicationDbContext d){try{await d.SaveChangesAsync();return true;}catch(InvalidOperationException e)when(e.Message.Contains("cupo")){return false;}}
  var concurrentes=await Task.WhenAll(Guardar(a),Guardar(b));Check(concurrentes.Count(x=>x)==1,"Dos altas simultaneas no sobrepasan el ultimo cupo");
 }
 var registro=await db.LicenciasEmpresa.SingleAsync();var vencida=c with{Revision=2,Desde=hoy.AddMonths(-2),Hasta=hoy.AddDays(-2)};registro.Revision=2;registro.DocumentoJson=JsonSerializer.Serialize(PoliticaLicencia.Firmar(vencida,rsa),PoliticaLicencia.Json);await db.SaveChangesAsync();
 Check((await client.GetAsync($"/api/empresas/{empresa}/licencia")).IsSuccessStatusCode,"Estado y renovacion siguen disponibles al vencer");
 Check((await client.PostAsJsonAsync("/api/admin/usuarios",new{nombres="Nuevo",apellidos="Ficticio",password=pass})).StatusCode==HttpStatusCode.Forbidden,"Vencida impide nuevas operaciones administrativas");
 Check((await client.GetAsync("/api/admin/usuarios")).IsSuccessStatusCode,"Vencida conserva consulta de datos");
 var renovar=c with{Revision=3,UsuariosActivos=15};Check((await client.PostAsJsonAsync($"/api/empresas/{empresa}/licencia/activar",PoliticaLicencia.Firmar(renovar,rsa))).IsSuccessStatusCode,"Renovacion restaura vigencia y amplia cupo");
  await db.Entry(registro).ReloadAsync();registro.DocumentoJson="{}";await db.SaveChangesAsync();
 var invalida=await client.GetFromJsonAsync<JsonElement>($"/api/empresas/{empresa}/licencia");Check(invalida.GetProperty("estado").GetString()=="invalida","Licencia corrupta conserva panel de recuperacion");
 Check((await client.GetAsync($"/api/empresas/{empresa}/cuentas-contables")).StatusCode==HttpStatusCode.Forbidden,"Licencia corrupta no abre modulos");
 Check((await client.PostAsJsonAsync($"/api/empresas/{empresa}/licencia/activar",PoliticaLicencia.Firmar(renovar with{Revision=4},rsa))).IsSuccessStatusCode,"Renovacion valida recupera licencia corrupta");
  var nueva=await client.PostAsJsonAsync("/api/empresas",new{nombre="Nueva empresa ficticia"});nueva.EnsureSuccessStatusCode();var nuevaDatos=await nueva.Content.ReadFromJsonAsync<JsonElement>();var nuevaId=nuevaDatos.GetProperty("id").GetGuid();
 Check(await db.LicenciasEmpresa.AnyAsync(x=>x.EmpresaId==nuevaId&&x.Revision==0),"Empresa nueva requiere su propia activacion");
 var nuevoLogin=await client.PostAsJsonAsync("/api/auth/login",new{empresaId=nuevaId,nombreUsuario="admin",password=pass});nuevoLogin.EnsureSuccessStatusCode();var nuevoToken=await nuevoLogin.Content.ReadFromJsonAsync<JsonElement>();client.DefaultRequestHeaders.Authorization=new("Bearer",nuevoToken.GetProperty("token").GetString());
 Check((await client.GetFromJsonAsync<JsonElement>($"/api/empresas/{nuevaId}/licencia")).GetProperty("estado").GetString()=="activacion_pendiente","Empresa nueva puede consultar y activar su licencia");
 Check((await client.GetAsync($"/api/empresas/{nuevaId}/cuentas-contables")).StatusCode==HttpStatusCode.Forbidden,"Empresa nueva no hereda acceso sin licencia");
 Console.WriteLine($"COMPLETADO: {checks} comprobaciones de licencias.");
 if(Environment.GetEnvironmentVariable("KENSEI_LICENCIAS_PREVIEW")=="1") {Console.WriteLine("Revision visual local disponible");await app.WaitForShutdownAsync();}
}finally{await app.StopAsync();await db.Database.EnsureDeletedAsync();}
