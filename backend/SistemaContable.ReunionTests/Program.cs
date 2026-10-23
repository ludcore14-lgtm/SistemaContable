using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Reportes;
using SistemaContable.Api.Services.Seguridad;

var nombre="Kensei_ReunionTests_"+Guid.NewGuid().ToString("N");
var conn=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder{DataSource=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER")??throw new Exception("Falta servidor de pruebas"),InitialCatalog=nombre,IntegratedSecurity=true,TrustServerCertificate=true}.ConnectionString;
var directorio=Path.GetFullPath(args.FirstOrDefault()??"revision-reportes");Directory.CreateDirectory(Path.Combine(directorio,"Originales","Consultas"));
var key=Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Configuration["Reportes:Directorio"]=directorio;
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(conn));builder.Services.AddApplicationServices();
builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<JwtSettings>>(Microsoft.Extensions.Options.Options.Create(new JwtSettings{Key=key,Issuer="reunion-test",Audience="reunion-test",ExpirationMinutes=10}));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer="reunion-test",ValidateAudience=true,ValidAudience="reunion-test",ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),ValidateLifetime=true});
builder.Services.AddAuthorization(o=>o.AddPolicy("SuperUsuario",p=>p.RequireAuthenticatedUser().RequireClaim("esSuperUsuario","true")));
builder.Services.AddScoped<AccesoAplicacionFilter>();builder.Services.AddScoped<LicenciaAplicacionFilter>();builder.Services.AddControllers(o=>{o.Filters.AddService<AccesoAplicacionFilter>();o.Filters.AddService<LicenciaAplicacionFilter>();}).AddApplicationPart(typeof(ConsultasController).Assembly);
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();
await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(conn).Options);
int n=0;void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);Console.WriteLine($"PASS {++n}: {mensaje}");}
var fecha=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));var empresa=new Empresa{Nombre="Clínica ficticia de revisión"};var otra=new Empresa{Nombre="Otra empresa ficticia"};
var clave=Guid.NewGuid().ToString("N")+"A!";var hash=new PasswordService().HashPassword(clave);
var medico=new Usuario{EmpresaId=empresa.Id,Nombre="Profesional de revisión",NombreUsuario="medico",PasswordHash=hash};var recepcion=new Usuario{EmpresaId=empresa.Id,Nombre="Recepción ficticia",NombreUsuario="recepcion",PasswordHash=hash};
var paciente=new PacienteConsulta{EmpresaId=empresa.Id,Nombre="Paciente ficticio de revisión"};var ajeno=new PacienteConsulta{EmpresaId=otra.Id,Nombre="Paciente de otra empresa"};
HttpClient http=null!;
async Task<JsonElement> Json(HttpResponseMessage r){r.EnsureSuccessStatusCode();return await r.Content.ReadFromJsonAsync<JsonElement>();}
async Task<string> Login(Usuario u){http.DefaultRequestHeaders.Authorization=null;return (await Json(await http.PostAsJsonAsync("/api/auth/login",new{nombreUsuario=u.NombreUsuario,password=clave,empresaId=empresa.Id}))).GetProperty("token").GetString()!;}
void Como(string t)=>http.DefaultRequestHeaders.Authorization=new("Bearer",t);
string Base()=> $"/api/empresas/{empresa.Id}/consultas";
object Cita(int h,int fin,string? motivo=null,int? version=null)=>new{pacienteId=paciente.Id,fecha,hora=$"{h:00}:00:00",fin=$"{fin:00}:00:00",profesional="Profesional de revisión",motivoReprogramacion=motivo,version};
async Task<Guid> Consulta(string tratamiento){var j=await Json(await http.PostAsJsonAsync(Base(),new{pacienteId=paciente.Id,citaId=(Guid?)null,fecha,profesional="Ignorar nombre de cliente",motivo="Revisión ficticia",hallazgos="Hallazgo ficticio no imprimible",diagnostico="Diagnóstico ficticio no imprimible",indicaciones="Indicaciones ficticias registradas por el profesional.",recetario=tratamiento,graduacion="",pesoKg=70,estaturaCm=175}));return j.GetProperty("id").GetGuid();}
try{
 await db.Database.MigrateAsync();db.AddRange(empresa,otra,medico,recepcion,paciente,ajeno);await db.SaveChangesAsync();await new PermisoCatalogoService(db).SincronizarAsync();
 foreach(var (u,clinico) in new[]{(medico,true),(recepcion,false)}){var m=new UsuarioEmpresa{EmpresaId=empresa.Id,UsuarioId=u.Id};var rol=new Rol{EmpresaId=empresa.Id,Nombre=u.Nombre};db.AddRange(m,rol,new UsuarioEmpresaRol{UsuarioEmpresaId=m.Id,RolId=rol.Id});foreach(var codigo in new[]{"consultas.ver","consultas.editar"}.Concat(clinico?new[]{"consultas.medicos"}:[])){var p=await db.Permisos.SingleAsync(x=>x.Codigo==codigo);db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=p.Id});}}await db.SaveChangesAsync();
 using(var plantilla=RecetarioFastReport.PlantillaTermica())plantilla.Save(Path.Combine(directorio,"Originales","Consultas","TratamientoTermico.frx"));
 using(var plantilla=RecetarioFastReport.PlantillaBase())plantilla.Save(Path.Combine(directorio,"Originales","Consultas","Recetario.frx"));
 await app.StartAsync();http=new(){BaseAddress=new Uri(app.Urls.Single())};
 Check((await http.GetAsync(Base()+$"/horarios?desde={fecha:yyyy-MM-dd}&hasta={fecha:yyyy-MM-dd}&profesional=X")).StatusCode==HttpStatusCode.Unauthorized,"Calendario exige sesión");
 var tm=await Login(medico);var tr=await Login(recepcion);Como(tm);
 var inicial=await Json(await http.PostAsJsonAsync(Base()+"/citas",Cita(9,10)));var citaId=inicial.GetProperty("id").GetGuid();
 var horarios=await Json(await http.GetAsync(Base()+$"/horarios?desde={fecha:yyyy-MM-dd}&hasta={fecha.AddDays(6):yyyy-MM-dd}&profesional=Profesional%20de%20revisi%C3%B3n"));
 Check(horarios.GetArrayLength()==1,"Calendario incluye cita programada del profesional");Check(!horarios[0].TryGetProperty("pacienteId",out _)&&!horarios.ToString().Contains("Paciente ficticio"),"Disponibilidad no expone ficha ni identidad del paciente");
 Check((await http.GetAsync(Base()+$"/horarios?desde={fecha:yyyy-MM-dd}&hasta={fecha.AddDays(50):yyyy-MM-dd}&profesional=X")).StatusCode==HttpStatusCode.BadRequest,"Calendario limita el rango consultado");
 Check((await http.GetAsync($"/api/empresas/{otra.Id}/consultas/horarios?desde={fecha:yyyy-MM-dd}&hasta={fecha:yyyy-MM-dd}&profesional=X")).StatusCode==HttpStatusCode.Forbidden,"Calendario no cruza empresas");
 Check((await http.PutAsJsonAsync(Base()+$"/citas/{citaId}",Cita(10,11))).StatusCode==HttpStatusCode.BadRequest,"Reprogramar requiere motivo");Check(!await db.ReprogramacionesCita.AnyAsync(),"Rechazo no crea un historial ficticio");
 Check((await http.PutAsJsonAsync(Base()+$"/citas/{citaId}",Cita(10,11,"Cambio solicitado por paciente",99))).StatusCode==HttpStatusCode.Conflict,"Versión anterior no sobrescribe la cita");
 var cambiada=await Json(await http.PutAsJsonAsync(Base()+$"/citas/{citaId}",Cita(10,11,"Cambio solicitado por paciente",1)));
 Check(cambiada.GetProperty("version").GetInt32()==2,"Reprogramación incrementa versión");var cambio=await db.ReprogramacionesCita.SingleAsync();Check(cambio.HoraAnterior==new TimeOnly(9,0)&&cambio.HoraNueva==new TimeOnly(10,0)&&cambio.Motivo=="Cambio solicitado por paciente"&&cambio.UsuarioId==medico.Id,"Historial conserva horario anterior, nuevo, motivo y autor");
 Check((await Json(await http.GetAsync(Base()+$"/citas/{citaId}/reprogramaciones"))).GetArrayLength()==1,"Historial se puede consultar desde la cita");
 await Json(await http.PostAsJsonAsync(Base()+"/citas",Cita(12,13)));
 Check((await http.PutAsJsonAsync(Base()+$"/citas/{citaId}",Cita(12,13,"Intento ocupado",2))).StatusCode==HttpStatusCode.Conflict,"Reprogramación mantiene protección contra solapamientos");Check(await db.ReprogramacionesCita.CountAsync()==1,"Conflicto de horario no agrega historia");
 var fichaRuta=Base()+$"/pacientes/{paciente.Id}/ficha-medica";
 await Json(await http.PutAsJsonAsync(fichaRuta,new{version=0,estadoAlergias="Registradas",alergias="Alergia ficticia",antecedentesPersonales="Antecedente previo",antecedentesFamiliares="Antecedente familiar",medicamentosActuales="Tratamiento anterior referido"}));
 var consulta=await Consulta("Tratamiento ficticio A\nDosis, frecuencia y duración de ejemplo para revisar el formato.");
 Como(tr);Check((await http.PostAsJsonAsync(Base()+$"/{consulta}/medicamentos-actuales",new{versionFicha=1})).StatusCode==HttpStatusCode.Forbidden,"Recepción no modifica medicamentos actuales");Como(tm);
 Check((await http.PostAsJsonAsync(Base()+$"/{consulta}/medicamentos-actuales",new{versionFicha=0})).StatusCode==HttpStatusCode.Conflict,"Ficha modificada exige revisar versión");
 await Json(await http.PostAsJsonAsync(Base()+$"/{consulta}/medicamentos-actuales",new{versionFicha=1}));
 var f=await Json(await http.GetAsync(fichaRuta));Check(f.GetProperty("version").GetInt32()==2&&f.GetProperty("medicamentosActuales").GetString()!.Contains("Tratamiento anterior referido")&&f.GetProperty("medicamentosActuales").GetString()!.Contains("Tratamiento ficticio A"),"Agrega tratamiento completo conservando medicamentos anteriores");
 Check(f.GetProperty("alergias").GetString()=="Alergia ficticia"&&f.GetProperty("antecedentesPersonales").GetString()=="Antecedente previo","Actualización conserva alergias y antecedentes");
 var repetido=await Json(await http.PostAsJsonAsync(Base()+$"/{consulta}/medicamentos-actuales",new{versionFicha=1}));Check(repetido.GetProperty("yaAgregado").GetBoolean()&&await db.FichasMedicas.CountAsync()==2,"Reintento no duplica tratamiento ni revisión");
 var otraConsulta=await Consulta("Tratamiento ficticio B");var respuestas=await Task.WhenAll(http.PostAsJsonAsync(Base()+$"/{otraConsulta}/medicamentos-actuales",new{versionFicha=2}),http.PostAsJsonAsync(Base()+$"/{otraConsulta}/medicamentos-actuales",new{versionFicha=2}));Check(respuestas.All(x=>x.IsSuccessStatusCode)&&await db.FichasMedicas.CountAsync()==3,"Solicitudes simultáneas incorporan tratamiento una sola vez");
 var largo=await Consulta(new string('X',5000));Check((await http.PostAsJsonAsync(Base()+$"/{largo}/medicamentos-actuales",new{versionFicha=3})).StatusCode==HttpStatusCode.BadRequest,"Límite de ficha no recorta ni reemplaza información");Check(await db.FichasMedicas.CountAsync()==3,"Exceso de longitud no crea revisión");
 var pdf=await Json(await http.GetAsync(Base()+$"/{consulta}/recetario?termico=true"));var bytes=Convert.FromBase64String(pdf.GetProperty("pdfBase64").GetString()!);await File.WriteAllBytesAsync(Path.Combine(directorio,"Tratamiento-termico-80mm.pdf"),bytes);Check(Encoding.ASCII.GetString(bytes,0,5)=="%PDF-","Tratamiento térmico genera PDF válido");
 var rect=Regex.Match(Encoding.ASCII.GetString(bytes),@"/MediaBox\s*\[\s*0\s+0\s+([\d.]+)");Check(rect.Success&&Math.Abs(double.Parse(rect.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)-80*72/25.4)<1,"PDF térmico utiliza ancho de 80 mm");
 var carpeta=Path.Combine(directorio,"Empresas","ClinicaFicticia");Directory.CreateDirectory(Path.Combine(carpeta,"Consultas"));await File.WriteAllTextAsync(Path.Combine(carpeta,"Empresa.json"),JsonSerializer.Serialize(new{Id=empresa.Id,Nombre=empresa.Nombre}));
 using(var propia=RecetarioFastReport.PlantillaTermica()){((FastReport.ReportPage)propia.Pages[0]).PaperWidth=100;propia.Save(Path.Combine(carpeta,"Consultas","TratamientoTermico.frx"));}
 var personalizado=await Json(await http.GetAsync(Base()+$"/{consulta}/recetario?termico=true"));var textoPdf=Encoding.ASCII.GetString(Convert.FromBase64String(personalizado.GetProperty("pdfBase64").GetString()!));var rectPropia=Regex.Match(textoPdf,@"/MediaBox\s*\[\s*0\s+0\s+([\d.]+)");Check(rectPropia.Success&&Math.Abs(double.Parse(rectPropia.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)-100*72/25.4)<1,"PDF respeta tamaño personalizado por empresa en FRX");
 Check((await http.GetAsync($"/api/empresas/{otra.Id}/consultas/{consulta}/recetario?termico=true")).StatusCode==HttpStatusCode.Forbidden,"PDF térmico respeta empresa de sesión");
 File.Delete(Path.Combine(carpeta,"Consultas","TratamientoTermico.frx"));
 var largoPdf=await Json(await http.GetAsync(Base()+$"/{largo}/recetario?termico=true"));await File.WriteAllBytesAsync(Path.Combine(directorio,"Tratamiento-termico-largo.pdf"),Convert.FromBase64String(largoPdf.GetProperty("pdfBase64").GetString()!));Check(await db.ConsultasAgenda.CountAsync()==3,"Imprimir no modifica las consultas");
 Console.WriteLine($"COMPLETADO: {n} comprobaciones de cambios de consultas.");
}finally{await app.StopAsync();if(!nombre.StartsWith("Kensei_ReunionTests_"))throw new Exception("Base no temporal");await db.Database.EnsureDeletedAsync();Console.WriteLine("Base temporal retirada.");}
