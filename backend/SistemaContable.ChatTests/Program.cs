using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;
var nombre="Kensei_ChatTests_"+Guid.NewGuid().ToString("N");
var conn=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder{DataSource=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER"),InitialCatalog=nombre,IntegratedSecurity=true,TrustServerCertificate=true}.ConnectionString;
using var rsa=RSA.Create(3072);var key=Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
var builder=WebApplication.CreateBuilder(args);builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Configuration["Licencias:ClavePublicaPem"]=rsa.ExportSubjectPublicKeyInfoPem();
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(conn));builder.Services.AddApplicationServices();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<JwtSettings>>(Microsoft.Extensions.Options.Options.Create(new JwtSettings{Key=key,Issuer="chat-test",Audience="chat-test",ExpirationMinutes=10}));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>o.TokenValidationParameters=new TokenValidationParameters{ValidateIssuer=true,ValidIssuer="chat-test",ValidateAudience=true,ValidAudience="chat-test",ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),ValidateLifetime=true});
builder.Services.AddAuthorization(o=>o.AddPolicy("SuperUsuario",p=>p.RequireAuthenticatedUser().RequireClaim("esSuperUsuario","true")));
builder.Services.AddScoped<AccesoAplicacionFilter>();builder.Services.AddScoped<LicenciaAplicacionFilter>();builder.Services.AddControllers(o=>{o.Filters.AddService<AccesoAplicacionFilter>();o.Filters.AddService<LicenciaAplicacionFilter>();}).AddApplicationPart(typeof(ChatController).Assembly);
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(conn).Options,builder.Configuration);
int checks=0;void Check(bool b,string s){if(!b)throw new Exception(s);Console.WriteLine($"PASS {++checks}: {s}");}
var pass=Guid.NewGuid().ToString("N")+"A!";var hash=new PasswordService().HashPassword(pass);
var a=new Empresa{Nombre="Chat ficticio A"};var b=new Empresa{Nombre="Chat ficticio B"};
Usuario Cuenta(string n,Empresa? e,bool admin=false,bool owner=false)=>new(){EmpresaId=e?.Id,Nombre=n,NombreUsuario=n,PasswordHash=hash,EsSuperUsuario=admin,EsPropietario=owner};
var alice=Cuenta("alice",a);var bob=Cuenta("bob",a);var admin=Cuenta("admin",a,true);var ajeno=Cuenta("alice",b);var propietario=Cuenta("kensei",null,true,true);
HttpClient http=null!;
async Task<string> Login(Usuario u,Empresa e){http.DefaultRequestHeaders.Authorization=null;var r=await http.PostAsJsonAsync("/api/auth/login",new{empresaId=e.Id,nombreUsuario=u.NombreUsuario,password=pass});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;}
void Como(string token)=>http.DefaultRequestHeaders.Authorization=new("Bearer",token);
async Task<JsonElement> Get(string url){var r=await http.GetAsync(url);r.EnsureSuccessStatusCode();return await r.Content.ReadFromJsonAsync<JsonElement>();}
async Task<JsonElement> Post(string url,object data){var r=await http.PostAsJsonAsync(url,data);r.EnsureSuccessStatusCode();return await r.Content.ReadFromJsonAsync<JsonElement>();}
string Raiz(Empresa e)=>$"/api/empresas/{e.Id}";
object Mensaje(string texto,Guid? solicitud=null)=>new{texto,solicitudId=solicitud??Guid.NewGuid()};
try{
 await db.Database.MigrateAsync();db.Empresas.AddRange(a,b);await db.SaveChangesAsync();db.Usuarios.AddRange(alice,bob,admin,ajeno,propietario);foreach(var u in new[]{alice,bob,admin,ajeno})db.UsuarioEmpresas.Add(new(){EmpresaId=u.EmpresaId!.Value,UsuarioId=u.Id});await db.SaveChangesAsync();
 await app.StartAsync();http=new(){BaseAddress=new Uri(app.Urls.Single())};
 Check((await http.GetAsync(Raiz(a)+"/chat")).StatusCode==HttpStatusCode.Unauthorized,"Anonimo no consulta chats");
 var ta=await Login(alice,a);var tb=await Login(bob,a);var tad=await Login(admin,a);var tx=await Login(ajeno,b);var tp=await Login(propietario,a);
 Como(ta);var usuarios=await Get(Raiz(a)+"/chat/usuarios");Check(usuarios.EnumerateArray().All(u=>u.GetProperty("id").GetGuid()!=ajeno.Id),"Selector no expone usuarios de otra empresa");
 Check((await http.PostAsJsonAsync(Raiz(a)+"/chat",new{usuarioId=ajeno.Id})).StatusCode==HttpStatusCode.BadRequest,"No abre conversacion con otra empresa");
 Check((await http.PostAsJsonAsync(Raiz(a)+"/chat",new{usuarioId=alice.Id})).StatusCode==HttpStatusCode.BadRequest,"No abre conversacion consigo mismo");
 var conv=(await Post(Raiz(a)+"/chat",new{usuarioId=bob.Id})).GetProperty("id").GetGuid();Como(tb);Check((await Post(Raiz(a)+"/chat",new{usuarioId=alice.Id})).GetProperty("id").GetGuid()==conv,"Una sola conversacion por pareja");
 Como(ta);var solicitud=Guid.NewGuid();var primero=(await Post(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje("Mensaje ficticio <b>sin HTML</b>",solicitud))).GetProperty("id").GetInt64();Check((await Post(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje("Mensaje ficticio <b>sin HTML</b>",solicitud))).GetProperty("id").GetInt64()==primero,"Reintento no duplica el mensaje");
 Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje("Distinto",solicitud))).StatusCode==HttpStatusCode.Conflict,"Solicitud repetida no cambia contenido");
 Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje(" "))).StatusCode==HttpStatusCode.BadRequest,"Rechaza mensaje vacio");
 Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje(new string('a',4001)))).StatusCode==HttpStatusCode.BadRequest,"Limita longitud de los mensajes");
 Como(tx);Check((await http.GetAsync(Raiz(a)+$"/chat/{conv}/mensajes")).StatusCode==HttpStatusCode.Forbidden,"Bloquea ruta de empresa ajena");Check((await http.GetAsync(Raiz(b)+$"/chat/{conv}/mensajes")).StatusCode==HttpStatusCode.NotFound,"Bloquea identificador de conversacion ajena");
 Como(tad);Check((await http.GetAsync(Raiz(a)+$"/chat/{conv}/mensajes")).StatusCode==HttpStatusCode.NotFound,"Administrador de cliente no lee chats privados ajenos");Check((await http.GetAsync("/api/soporte")).StatusCode==HttpStatusCode.Forbidden,"Administrador de cliente no es operador de soporte");
 Check((await http.PostAsJsonAsync("/api/admin/usuarios",new{nombres="No",apellidos="Elevar",nombreUsuario="nuevoadmin",password=pass,administrador=true})).StatusCode==HttpStatusCode.Forbidden,"Cliente no crea privilegios de administrador propietario");
 Como(tb);Check((await Get(Raiz(a)+"/chat/resumen")).GetProperty("internos").GetInt32()==1,"Cuenta no leidos del destinatario");await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/leer",new{hastaId=primero});Check((await Get(Raiz(a)+"/chat/resumen")).GetProperty("internos").GetInt32()==0,"Marca lectura de la cuenta correcta");
 Como(ta);await Post(Raiz(a)+"/chat-soporte",Mensaje("Necesito soporte ficticio"));var sa=await Get(Raiz(a)+"/chat-soporte");var sid=sa.GetProperty("conversacionId").GetGuid();Check(sa.GetProperty("configurado").GetBoolean(),"Soporte detecta la cuenta del propietario");
 Como(tb);Check((await Get(Raiz(a)+"/chat-soporte")).GetProperty("conversacionId").ValueKind==JsonValueKind.Null,"Soporte de un empleado es privado frente a otro");
 Como(tx);await Post(Raiz(b)+"/chat-soporte",Mensaje("Soporte ficticio empresa B"));
 Como(tp);var bandeja=await Get("/api/soporte");Check(bandeja.GetArrayLength()==2,"Propietario atiende soporte de ambas empresas");Check((await http.GetAsync($"/api/soporte/{conv}/mensajes")).StatusCode==HttpStatusCode.NotFound,"Bandeja de soporte no accede a chats internos");
 var respuesta=(await Post($"/api/soporte/{sid}/mensajes",Mensaje("Respuesta de soporte ficticia"))).GetProperty("id").GetInt64();Check(await db.ChatMensajes.AnyAsync(m=>m.Id==respuesta&&m.EmisorId==propietario.Id&&m.EsSoporte),"Respuesta identifica al propietario en el servidor");
 Como(ta);Check((await Get(Raiz(a)+"/chat/resumen")).GetProperty("soporte").GetInt32()==1,"Cliente recibe indicador de respuesta de soporte");var lectura=await http.PostAsJsonAsync(Raiz(a)+$"/chat-soporte/{sid}/leer",new{hastaId=respuesta});Check(lectura.IsSuccessStatusCode,"Cliente marca su respuesta de soporte leida");
 Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/leer",new{hastaId=respuesta})).StatusCode==HttpStatusCode.BadRequest,"Lectura rechaza mensaje de otra conversacion");
 Como(tb);Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat-soporte/{sid}/leer",new{hastaId=respuesta})).StatusCode==HttpStatusCode.NotFound,"Otro empleado no cambia lectura de soporte privado");
 var contrato=new ContratoLicencia(1,Guid.NewGuid(),a.Id,1,"mensual",PoliticaLicencia.Hoy.AddMonths(-2),PoliticaLicencia.Hoy.AddDays(-2),10,["contabilidad"]);db.LicenciasEmpresa.Add(new(){EmpresaId=a.Id,Revision=1,DocumentoJson=JsonSerializer.Serialize(PoliticaLicencia.Firmar(contrato,rsa),PoliticaLicencia.Json),InstaladaUtc=DateTimeOffset.UtcNow,InstaladaPor=propietario.Id});await db.SaveChangesAsync();
 Como(ta);Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje("No permitido"))).StatusCode==HttpStatusCode.Forbidden,"Licencia vencida limita chat interno de clientes");Check((await http.PostAsJsonAsync(Raiz(a)+"/chat-soporte",Mensaje("Solicitar renovacion"))).IsSuccessStatusCode,"Soporte sigue disponible al vencer licencia");
 Como(tp);Check((await http.GetAsync(Raiz(a)+"/cuentas-contables")).IsSuccessStatusCode,"Propietario accede sin licencia empresarial");Check((await Get(Raiz(a)+"/licencia")).GetProperty("usuariosActivos").GetInt32()==3,"Propietario no consume cupo de la empresa");
 var nueva=(await Post("/api/empresas",new{nombre="Nueva ficticia del propietario"})).GetProperty("id").GetGuid();Check(await db.Usuarios.CountAsync(u=>u.NombreUsuario=="kensei")==1,"Crear empresa no duplica la identidad propietaria");
 var tc=await Login(propietario,new Empresa{Id=nueva,Nombre="Nueva"});Como(tc);Check((await Get(Raiz(new Empresa{Id=nueva,Nombre="Nueva"})+"/chat/resumen")).GetProperty("operador").GetBoolean(),"Propietario puede entrar a empresa nueva sin consumir licencia");
 var adminNuevo=await Post("/api/admin/usuarios",new{nombres="Administrador",apellidos="Cliente",nombreUsuario="admincliente",password=pass,administrador=true});Check(adminNuevo.GetProperty("esSuperUsuario").GetBoolean()&&!await db.Usuarios.Where(u=>u.NombreUsuario=="admincliente").Select(u=>u.EsPropietario).SingleAsync(),"Propietario crea administrador de cliente sin otorgar propiedad");
 Como(tad);admin.Activo=false;await db.SaveChangesAsync();Check((await http.GetAsync(Raiz(a)+"/chat")).StatusCode==HttpStatusCode.Unauthorized,"Desactivar cuenta revoca el chat con token anterior");
 // Restore a license for pagination and transport tests, preserving all previous message identities.
 db.ChangeTracker.Clear();var lic=await db.LicenciasEmpresa.SingleAsync(l=>l.EmpresaId==a.Id);lic.Revision=2;lic.DocumentoJson=JsonSerializer.Serialize(PoliticaLicencia.Firmar(contrato with{Revision=2,Hasta=PoliticaLicencia.Hoy.AddDays(20)},rsa),PoliticaLicencia.Json);await db.SaveChangesAsync();
 for(int i=0;i<60;i++)db.ChatMensajes.Add(new(){ConversacionId=conv,EmisorId=bob.Id,SolicitudId=Guid.NewGuid(),Texto="Historial ficticio "+i,CreadoUtc=DateTimeOffset.UtcNow.AddHours(-1)});await db.SaveChangesAsync();Como(ta);var recientes=(await Get(Raiz(a)+$"/chat/{conv}/mensajes")).GetProperty("mensajes");Check(recientes.GetArrayLength()==50,"Pagina mensajes de cincuenta en cincuenta");var minimo=recientes[0].GetProperty("id").GetInt64();var previos=(await Get(Raiz(a)+$"/chat/{conv}/mensajes?antesDe={minimo}")).GetProperty("mensajes");Check(previos.GetArrayLength()>0&&previos.EnumerateArray().All(m=>m.GetProperty("id").GetInt64()<minimo),"Historial anterior no repite mensajes recientes");
 var maximo=recientes[49].GetProperty("id").GetInt64();Check((await Get(Raiz(a)+$"/chat/{conv}/mensajes?despuesDe={maximo}")).GetProperty("mensajes").GetArrayLength()==0,"Consulta incremental no duplica mensajes");
 await using(var otra=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(conn).Options,builder.Configuration))Check(await otra.ChatMensajes.AnyAsync(m=>m.Id==primero),"Mensajes persistidos sobreviven al contexto de la peticion");
 for(int i=0;i<30;i++)db.ChatMensajes.Add(new(){ConversacionId=conv,EmisorId=alice.Id,SolicitudId=Guid.NewGuid(),Texto="Limite ficticio"});await db.SaveChangesAsync();Check((await http.PostAsJsonAsync(Raiz(a)+$"/chat/{conv}/mensajes",Mensaje("Exceso"))).StatusCode==HttpStatusCode.TooManyRequests,"Controla exceso de mensajes por emisor");
 Console.WriteLine($"COMPLETADO: {checks} comprobaciones de chat y propietario.");
}finally{await app.StopAsync();await db.Database.EnsureDeletedAsync();Console.WriteLine("Base temporal de chat eliminada.");}