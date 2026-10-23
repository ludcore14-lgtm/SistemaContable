using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Logging.Abstractions;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Comunicacion;
using SistemaContable.Api.Services.Educacion;
using SistemaContable.Api.Services.Seguridad;

var repoPrueba=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../.."));
int checks=0;
void Check(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine($"PASS {++checks}: {nombre}");}
var empresa=Guid.NewGuid();var otra=Guid.NewGuid();var enero=new EduCargo{EmpresaId=empresa,Mes=new(2030,1,1),Mensualidad=500};
SaldoColegiatura S(EduCargo c,DateOnly f,params EduPago[] ps)=>SaldoEducacion.Calcular(c,ps,f);
Check(S(enero,new(2030,1,16)).Mora==0,"Día 16 sin mora");
Check(S(enero,new(2030,1,17)).Mora==15,"Día 17 cobra Q15");
Check(S(enero,new(2030,1,18)).Mora==30,"Incluye día de pago");
Check(S(enero,new(2030,2,16)).Mora==225,"Mora anterior congelada en Q225 del 1 al 16");
var febrero=new EduCargo{EmpresaId=empresa,Mes=new(2030,2,1),Mensualidad=500};
Check(S(enero,new(2030,2,17)).Mora+S(febrero,new(2030,2,17)).Mora==240,"Nueva mensualidad agrega Q15 sin duplicar la anterior");
Check(S(febrero,new(2030,3,1)).Mora==180,"Febrero calcula días reales");
Check(S(new(){Mes=new(2032,2,1),Mensualidad=500},new(2032,3,1)).Mora==195,"Febrero bisiesto");
Check(S(new(){Mes=new(2030,4,1),Mensualidad=500},new(2030,5,1)).Mora==210,"Mes de 30 días");
var liquida=new EduPago{EmpresaId=empresa,CargoId=enero.Id,Fecha=new(2030,1,18),Mensualidad=500};
Check(S(enero,new(2030,2,1),liquida).Mora==30,"Al liquidar principal se conserva solo mora generada hasta ese día");
Check(S(enero,new(2030,1,18),new EduPago(){EmpresaId=empresa,CargoId=enero.Id,Fecha=new(2030,1,17),Mora=15}).Mensualidad==500,"Pagar mora no abona mensualidad");
Check(S(enero,new(2030,1,18),new EduPago(){EmpresaId=empresa,CargoId=enero.Id,Fecha=new(2030,1,17),Mora=15}).Mora==15,"Mora pagada se descuenta sin detener acumulación");
liquida.Anulado=true;Check(S(enero,new(2030,1,31),liquida).Mora==225,"Anular pago restituye cálculo de mora");
Check(RecordatoriosEducacion.Fecha(new DateTimeOffset(2030,1,10,2,0,0,TimeSpan.Zero)).Day==9,"Cambio de día usa Guatemala");
Check(!RecordatoriosEducacion.Email("a@example.test\r\nBcc: b@example.test"),"Rechaza salto de línea en destinatario");

using var rsa=RSA.Create(3072);
var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Licencias:ClavePublicaPem"]=rsa.ExportSubjectPublicKeyInfoPem(),["Reportes:Directorio"]=Path.Combine(repoPrueba,"Reportes")}).Build();
var nombre="Kensei_Educacion_Test_"+Guid.NewGuid().ToString("N");
var connection=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder{DataSource=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER")??@"(localdb)\MSSQLLocalDB",InitialCatalog=nombre,IntegratedSecurity=true,TrustServerCertificate=true}.ConnectionString;
var options=new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options;
await using var db=new ApplicationDbContext(options,cfg);
var builder=WebApplication.CreateBuilder(args);builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Configuration.AddConfiguration(cfg);
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(connection));builder.Services.AddApplicationServices();
var jwtKey=Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<JwtSettings>>(Microsoft.Extensions.Options.Options.Create(new JwtSettings{Key=jwtKey,Issuer="test",Audience="test",ExpirationMinutes=30}));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer="test",ValidateAudience=true,ValidAudience="test",ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),ValidateLifetime=true});
builder.Services.AddAuthorization(o=>o.AddPolicy("SuperUsuario",p=>p.RequireAuthenticatedUser().RequireClaim("esSuperUsuario","true")));
builder.Services.AddScoped<AccesoAplicacionFilter>();builder.Services.AddScoped<LicenciaAplicacionFilter>();builder.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());builder.Services.AddSingleton<ICorreoTransporte,FalsoCorreo>();
builder.Services.AddControllers(o=>{o.Filters.AddService<AccesoAplicacionFilter>();o.Filters.AddService<LicenciaAplicacionFilter>();}).AddApplicationPart(typeof(EducacionController).Assembly);
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();
try{
 await db.Database.MigrateAsync();
 db.Empresas.AddRange(new Empresa{Id=empresa,Nombre="Institución ficticia A"},new Empresa{Id=otra,Nombre="Institución ficticia B"});
 var owner=new Usuario{Nombre="Propietario ficticio",NombreUsuario="kensei",PasswordHash=new PasswordService().HashPassword(Guid.NewGuid()+"Aa!"),EsSuperUsuario=true,EsPropietario=true};db.Add(owner);
 var user=new Usuario{EmpresaId=empresa,Nombre="Cajero ficticio",NombreUsuario="cajero",PasswordHash=owner.PasswordHash};db.Add(user);
 var miembro=new UsuarioEmpresa{UsuarioId=user.Id,EmpresaId=empresa};db.Add(miembro);
 var hoy=SaldoEducacion.Hoy;
 var periodo=new PeriodoContable{EmpresaId=empresa,Anio=hoy.Year,Mes=hoy.Month,FechaInicio=new(hoy.Year,1,1),FechaFin=new(hoy.Year,12,31)};db.Add(periodo);
 CuentaContable C(string codigo,TipoCuenta tipo)=>new(){EmpresaId=empresa,Codigo=codigo,Nombre="Cuenta ficticia "+codigo,Tipo=tipo};
 var cx=C("1",TipoCuenta.Activo);var ingreso=C("4.1",TipoCuenta.Ingreso);var ingMora=C("4.2",TipoCuenta.Ingreso);var caja=C("2",TipoCuenta.Activo);db.AddRange(cx,ingreso,ingMora,caja);await db.SaveChangesAsync();
 db.ConfiguracionesVentaContable.Add(new(){EmpresaId=empresa,CuentaClienteGTQ=cx.Id,CuentaIngreso=ingreso.Id,CajaGTQ=caja.Id,TarjetasGTQ=caja.Id});await db.SaveChangesAsync();
 await app.StartAsync();using var client=new HttpClient{BaseAddress=new(app.Urls.Single())};
 void Token(Usuario u){using var scope=app.Services.CreateScope();client.DefaultRequestHeaders.Authorization=new("Bearer",scope.ServiceProvider.GetRequiredService<IJwtTokenService>().GenerateToken(u,empresa));}
 Token(owner);var url=$"/api/empresas/{empresa}/educacion";
 async Task<JsonElement> Post(string path,object data){var r=await client.PostAsJsonAsync(url+path,data);if(!r.IsSuccessStatusCode)throw new Exception("HTTP "+(int)r.StatusCode+" "+await r.Content.ReadAsStringAsync());return await r.Content.ReadFromJsonAsync<JsonElement>();}
 var conf=new ConfiguracionEducacionRequest(cx.Id,ingreso.Id,ingMora.Id,false,null,0);
 Check((await client.PutAsJsonAsync(url+"/configuracion",conf)).IsSuccessStatusCode,"Guarda cuentas contables");
 var manual=await Post("/carreras",new CarreraEducacionRequest("","Administración",875));var manualId=manual.GetProperty("id").GetGuid();
 Check(manual.GetProperty("codigo").GetString()!.StartsWith("CAR-"),"Registro individual asigna código opcional automáticamente");
 Check((await client.PostAsJsonAsync(url+"/carreras",new CarreraEducacionRequest("OTRA"," ADMINISTRACION ",900))).StatusCode==HttpStatusCode.BadRequest,"Rechaza carrera duplicada aunque cambien acentos o mayúsculas");
 var plantilla=new ImportarCarrerasRequest([new("","Ingeniería","975.50"),new("MED","Medicina","1250.00")]);
 var antesCarreras=await db.Set<EduCarrera>().CountAsync();var antesCargos=await db.Set<EduCargo>().CountAsync();
 var revision=await Post("/carreras/revisar-importacion",plantilla);
 Check(revision.GetProperty("nuevas").GetInt32()==2&&revision.GetProperty("errores").GetInt32()==0,"Revisa catálogo de nombre y costo mensual con códigos opcionales");
 Check(await db.Set<EduCarrera>().CountAsync()==antesCarreras&&await db.Set<EduCargo>().CountAsync()==antesCargos,"La revisión no guarda carreras ni genera mensualidades");
 Check((await client.PostAsJsonAsync(url+"/carreras/importar",plantilla)).StatusCode==HttpStatusCode.BadRequest,"Importar requiere revisión previa y solicitud única");
 periodo.Cerrado=true;await db.SaveChangesAsync();
 var confirmar=plantilla with{SolicitudId=Guid.NewGuid(),Huella=revision.GetProperty("huella").GetString()};
 var paralelos=await Task.WhenAll(client.PostAsJsonAsync(url+"/carreras/importar",confirmar),client.PostAsJsonAsync(url+"/carreras/importar",confirmar));
 Check(paralelos.All(r=>r.IsSuccessStatusCode)&&await db.Set<EduCarrera>().CountAsync()==antesCarreras+2,"Importación repetida simultánea no duplica carreras");
 Check(await db.Set<EduCargo>().CountAsync()==antesCargos&&await db.AsientosContables.CountAsync()==0,"Carga del catálogo no crea cobros ni requiere período contable abierto");
 periodo.Cerrado=false;await db.SaveChangesAsync();
 Check((await client.PostAsJsonAsync(url+"/carreras/importar",confirmar with{ActualizarExistentes=true})).StatusCode==HttpStatusCode.Conflict,"No reutiliza una solicitud con otra configuración de importación");
 var archivosDuplicados=new ImportarCarrerasRequest([new("X1","Enfermería","900"),new("X2","ENFERMERIA","950")]);
 var duplicados=await Post("/carreras/revisar-importacion",archivosDuplicados);Check(duplicados.GetProperty("errores").GetInt32()==2,"Señala ambas filas repetidas dentro del archivo");
 var invalido=new ImportarCarrerasRequest([new("BAD","Precio inválido","-5"),new("VALIDO","Carrera válida","800")]);var vistaInvalida=await Post("/carreras/revisar-importacion",invalido);
 Check(vistaInvalida.GetProperty("errores").GetInt32()==1,"Marca precio inválido por registro");
 var cuentaAntes=await db.Set<EduCarrera>().CountAsync();Check((await client.PostAsJsonAsync(url+"/carreras/importar",invalido with{SolicitudId=Guid.NewGuid(),Huella=vistaInvalida.GetProperty("huella").GetString()})).StatusCode==HttpStatusCode.BadRequest&&await db.Set<EduCarrera>().CountAsync()==cuentaAntes,"Archivo con errores se rechaza completo, sin altas parciales");
 Check((await client.PostAsJsonAsync(url+"/carreras/revisar-importacion",new ImportarCarrerasRequest(Enumerable.Range(1,501).Select(i=>new FilaCatalogoCarreras("X"+i,"Carrera "+i,"700")).ToArray()))).StatusCode==HttpStatusCode.BadRequest,"Límite de 500 carreras por carga");
 var tarifas=new ImportarCarrerasRequest([new("","Administración","950.25"),new("","Contaduría","650,50")]);var vistaTarifas=await Post("/carreras/revisar-importacion",tarifas);
 Check(vistaTarifas.GetProperty("omitidas").GetInt32()==1&&vistaTarifas.GetProperty("nuevas").GetInt32()==1,"Por defecto conserva existentes y agrega carreras nuevas");
 await Post("/carreras/importar",tarifas with{SolicitudId=Guid.NewGuid(),Huella=vistaTarifas.GetProperty("huella").GetString()});
 Check((await db.Set<EduCarrera>().AsNoTracking().SingleAsync(x=>x.Id==manualId)).Mensualidad==875,"No cambia tarifa existente sin opción explícita");
 var actualizar=tarifas with{ActualizarExistentes=true};var vistaActualizar=await Post("/carreras/revisar-importacion",actualizar);
 Check(vistaActualizar.GetProperty("actualizadas").GetInt32()==1&&vistaActualizar.GetProperty("filas")[0].GetProperty("mensualidadAnterior").GetDecimal()==875,"Revisión de actualización muestra precio anterior");
 var alumnoTarifa=await Post("/estudiantes",new EstudianteEducacionRequest("TARIFA","Estudiante tarifa","","","",true,false,manualId));
 var cargoAnterior=await Post("/cargos",new CargoEducacionRequest(alumnoTarifa.GetProperty("id").GetGuid(),new(hoy.Year,hoy.Month,1),875,Guid.NewGuid()));
 await Post("/carreras/importar",actualizar with{SolicitudId=Guid.NewGuid(),Huella=vistaActualizar.GetProperty("huella").GetString()});
 Check((await db.Set<EduCarrera>().AsNoTracking().SingleAsync(x=>x.Id==manualId)).Mensualidad==950.25m,"Actualiza tarifa existente al confirmarla explícitamente");
 Check((await db.Set<EduCargo>().AsNoTracking().SingleAsync(x=>x.Id==cargoAnterior.GetProperty("id").GetGuid())).Mensualidad==875,"Actualizar catálogo conserva importes de cargos anteriores");
 var nuevaCarga=new ImportarCarrerasRequest([new("NUEVA","Nueva carrera","800")]);var vistaVieja=await Post("/carreras/revisar-importacion",nuevaCarga);
 var actualCarreraPrueba=await db.Set<EduCarrera>().AsNoTracking().SingleAsync(x=>x.Id==manualId);
 Check((await client.PutAsJsonAsync(url+"/carreras/"+manualId,new CarreraEducacionRequest(actualCarreraPrueba.Codigo,actualCarreraPrueba.Nombre,1000,true,actualCarreraPrueba.Version))).IsSuccessStatusCode,"Edición individual de carrera sigue disponible");
 Check((await client.PutAsJsonAsync(url+"/carreras/"+manualId,new CarreraEducacionRequest(actualCarreraPrueba.Codigo,actualCarreraPrueba.Nombre,1100,true,actualCarreraPrueba.Version))).StatusCode==HttpStatusCode.Conflict,"Impide sobrescribir una tarifa editada en otra sesión");
 Check((await client.PostAsJsonAsync(url+"/carreras/importar",nuevaCarga with{SolicitudId=Guid.NewGuid(),Huella=vistaVieja.GetProperty("huella").GetString()})).StatusCode==HttpStatusCode.Conflict,"Revisión obsoleta requiere revisar nuevamente antes de importar");
 Check((await client.PostAsJsonAsync(url+"/cargos/generar-lote",new{})).StatusCode==HttpStatusCode.NotFound,"Retirado el endpoint de generación masiva de mensualidades");

 var alumno=await Post("/estudiantes",new EstudianteEducacionRequest("A001","Estudiante ficticio","Universidad","alumno@example.test","50255550000"));var alumnoId=alumno.GetProperty("id").GetGuid();
 Check((await client.PostAsJsonAsync(url+"/estudiantes",new EstudianteEducacionRequest("A001","Duplicado","","",""))).StatusCode==HttpStatusCode.BadRequest,"Código único por empresa");
 var mes=new DateOnly(hoy.Year,hoy.Month,1).AddMonths(-1);
 var cr=new CargoEducacionRequest(alumnoId,mes,500,Guid.NewGuid());var cargo=await Post("/cargos",cr);var cargoId=cargo.GetProperty("id").GetGuid();
 Check((await Post("/cargos",cr)).GetProperty("id").GetGuid()==cargoId,"Crear cargo es idempotente");
 Check((await client.PostAsJsonAsync(url+"/cargos",cr with{SolicitudId=Guid.NewGuid()})).StatusCode==HttpStatusCode.BadRequest,"No duplica mensualidad del mismo mes");
 var automatic=await client.GetFromJsonAsync<JsonElement>(url+"/cuenta-cobro?metodo=Efectivo");Check(automatic.GetProperty("id").GetGuid()==caja.Id,"Efectivo resuelve la cuenta configurada de la empresa");
 Check((await client.PostAsJsonAsync(url+"/pagos",new PagoEducacionRequest(cargoId,Guid.NewGuid(),1,0,cx.Id,"Efectivo","Cuenta incorrecta"))).StatusCode==HttpStatusCode.BadRequest,"Impide desviar un cobro hacia otra cuenta");
 var automaticCard=await client.GetFromJsonAsync<JsonElement>(url+"/cuenta-cobro?metodo=TarjetaCredito");Check(automaticCard.GetProperty("id").GetGuid()==caja.Id,"Tarjeta usa su cuenta configurada");
 var p1=new PagoEducacionRequest(cargoId,Guid.NewGuid(),0,15,Guid.Empty,"Efectivo","Prueba mora");var r1=await Post("/pagos",p1);
 var saldo=await client.GetFromJsonAsync<JsonElement>(url+$"/estudiantes/{alumnoId}/estado");
 Check(saldo.GetProperty("cargos")[0].GetProperty("saldo").GetProperty("mensualidad").GetDecimal()==500,"Cobro solo de mora conserva mensualidad íntegra");
 var doble=await Task.WhenAll(client.PostAsJsonAsync(url+"/pagos",p1),client.PostAsJsonAsync(url+"/pagos",p1));Check(doble.All(x=>x.IsSuccessStatusCode)&&await db.Set<EduPago>().CountAsync()==1,"Reintentos simultáneos no duplican pago");
 Check((await client.PostAsJsonAsync(url+"/pagos",p1 with{Mora=30})).StatusCode==HttpStatusCode.Conflict,"Rechaza reutilizar solicitud con otro importe");
 Check((await client.PostAsJsonAsync(url+"/pagos",p1 with{SolicitudId=Guid.NewGuid(),Mora=999})).StatusCode==HttpStatusCode.BadRequest,"Rechaza sobrepago de mora");
 Check((await client.PostAsJsonAsync(url+"/pagos",p1 with{SolicitudId=Guid.NewGuid(),Mora=-1})).StatusCode==HttpStatusCode.BadRequest,"Rechaza abono negativo");
 var p2=await Post("/pagos",p1 with{SolicitudId=Guid.NewGuid(),Mensualidad=100,Mora=0,Referencia="Prueba principal"});
 saldo=await client.GetFromJsonAsync<JsonElement>(url+$"/estudiantes/{alumnoId}/estado");Check(saldo.GetProperty("cargos")[0].GetProperty("saldo").GetProperty("mensualidad").GetDecimal()==400,"Abono solo a mensualidad");
 var p3=await Post("/pagos",p1 with{SolicitudId=Guid.NewGuid(),Mensualidad=50,Mora=15,Referencia="Prueba ambos"});Check(p3.GetProperty("mensualidad").GetDecimal()==50&&p3.GetProperty("mora").GetDecimal()==15,"Pago combinado conserva desglose");
 var grupos=await db.DetallesAsiento.GroupBy(x=>x.AsientoContableId).Select(g=>new{Debe=g.Sum(x=>x.Debe),Haber=g.Sum(x=>x.Haber)}).ToListAsync();Check(grupos.All(x=>x.Debe==x.Haber),"Todos los asientos cuadran");
 Check((await client.PostAsJsonAsync(url+$"/cargos/{cargoId}/anular",new{motivo="Prueba"})).StatusCode==HttpStatusCode.Conflict,"No anula cargo con pagos vigentes");
 await Post($"/pagos/{p3.GetProperty("id").GetGuid()}/anular",new{motivo="Corrección de prueba"});saldo=await client.GetFromJsonAsync<JsonElement>(url+$"/estudiantes/{alumnoId}/estado");Check(saldo.GetProperty("cargos")[0].GetProperty("saldo").GetProperty("mensualidad").GetDecimal()==400,"Anular cobro restituye principal y mora");
 Check((await client.GetAsync($"/api/empresas/{otra}/educacion/estudiantes")).StatusCode==HttpStatusCode.Forbidden,"Rechaza consulta de empresa ajena");
 Token(user);Check((await client.GetAsync(url+"/estudiantes")).StatusCode==HttpStatusCode.Forbidden,"Rechaza usuario sin permiso");
 await new PermisoCatalogoService(db).SincronizarAsync();var rol=new Rol{EmpresaId=empresa,Nombre="Caja educación",Descripcion="Prueba",Activo=true};db.Add(rol);db.Add(new UsuarioEmpresaRol{UsuarioEmpresaId=miembro.Id,RolId=rol.Id});var perm=await db.Permisos.SingleAsync(x=>x.Codigo=="educacion.ver");db.Add(new RolPermiso{RolId=rol.Id,PermisoId=perm.Id});await db.SaveChangesAsync();
 Check((await client.GetAsync(url+"/estudiantes")).IsSuccessStatusCode,"Permiso Educación habilita consulta");
 Check((await client.GetAsync(url+"/configuracion")).StatusCode==HttpStatusCode.Forbidden,"Solo propietario administra remitente y cuentas");
 Check((await client.PostAsJsonAsync(url+"/pagos",p1 with{SolicitudId=Guid.NewGuid()})).StatusCode==HttpStatusCode.Forbidden,"Consultar no habilita cobros");
 Check((await client.PostAsJsonAsync(url+"/carreras/revisar-importacion",plantilla)).StatusCode==HttpStatusCode.Forbidden,"Consultar estudiantes no autoriza importar tarifas");
 Token(owner);
 db.Add(new CuentaCorreo{EmpresaId=empresa,UsuarioId=owner.Id,Direccion="institucion@example.test",Nombre="Institución",Secreto="ficticio-no-smtp",FirmaTexto="Firma de institución"});await db.SaveChangesAsync();
 conf=conf with{RecordatoriosActivos=true,UsuarioCorreoId=owner.Id};Check((await client.PutAsJsonAsync(url+"/configuracion",conf)).IsSuccessStatusCode,"Activa avisos con remitente explícito");db.ChangeTracker.Clear();
 var reloj=new DateTimeOffset(new DateTime(hoy.Year,hoy.Month,10,9,0,0),TimeSpan.FromHours(-6));
 await RecordatoriosEducacion.Sincronizar(db,cfg,CancellationToken.None,reloj.AddDays(-1));Check(!await db.Set<EduAviso>().AnyAsync(),"Día 9 no programa avisos");
 await RecordatoriosEducacion.Sincronizar(db,cfg,CancellationToken.None,reloj);await RecordatoriosEducacion.Sincronizar(db,cfg,CancellationToken.None,reloj);Check(await db.Set<EduAviso>().CountAsync()==1,"Un recordatorio por estudiante y día");
 var aviso=await db.CorreosProgramados.SingleAsync(x=>x.TipoOrigen==RecordatoriosEducacion.Tipo);Check(aviso.Mensaje.Contains("Cargos pendientes:")&&aviso.Mensaje.Contains("Mora pendiente:"),"Correo desglosa conceptos");
 await RecordatoriosEducacion.Sincronizar(db,cfg,CancellationToken.None,reloj.AddDays(1));Check(await db.Set<EduAviso>().CountAsync()==2&&aviso.Estado=="Cancelado","Reinicio no recupera días anteriores");
 var actual=await db.CorreosProgramados.SingleAsync(x=>x.TipoOrigen==RecordatoriosEducacion.Tipo&&x.Estado=="Pendiente");
 var student=await db.Set<EduEstudiante>().SingleAsync(x=>x.Id==alumnoId);student.RecibirRecordatorios=false;await db.SaveChangesAsync();Check(!await RecordatoriosEducacion.Preparar(db,cfg,actual,CancellationToken.None,reloj.AddDays(1)),"Revocar avisos antes de envío cancela correo");
 student.RecibirRecordatorios=true;await db.SaveChangesAsync();
 var datos=await db.Set<EduCargo>().SingleAsync(x=>x.Id==cargoId);var historial=await db.Set<EduPago>().Where(x=>x.CargoId==cargoId).ToListAsync();var resta=SaldoEducacion.Calcular(datos,historial,hoy);
 await Post("/pagos",p1 with{SolicitudId=Guid.NewGuid(),Mensualidad=resta.Mensualidad,Mora=resta.Mora,Referencia="Liquidación"});Check(await RecordatoriosEducacion.Texto(db,student,hoy,CancellationToken.None)==null,"Sin saldo no produce correo");
 var nuevo=await Post("/cargos",new CargoEducacionRequest(alumnoId,new DateOnly(hoy.Year,hoy.Month,1),500,Guid.NewGuid()));
 var normalJson=await Post("/estudiantes",new EstudianteEducacionRequest("B002","Estudiante sin atraso","Universidad","normal@example.test","",true,false));var normalId=normalJson.GetProperty("id").GetGuid();await Post("/cargos",new CargoEducacionRequest(normalId,new DateOnly(hoy.Year,hoy.Month,1),500,Guid.NewGuid()));var normal=await db.Set<EduEstudiante>().SingleAsync(x=>x.Id==normalId);var sinatraso=await RecordatoriosEducacion.Texto(db,normal,new(hoy.Year,hoy.Month,15),CancellationToken.None);Check(sinatraso!.Value.Asunto.StartsWith("Recordatorio de pago")&&sinatraso.Value.Mensaje.Contains("todavía estás dentro del plazo"),"Sin mora envía recordatorio normal");
 // Prueba del worker real con transporte sustituido: nunca se contacta SMTP.
 if(hoy.Day>=10){var worker=new CorreoWorker(app.Services.GetRequiredService<IServiceScopeFactory>(),NullLogger<CorreoWorker>.Instance);await worker.ProcesarPendientes(CancellationToken.None);await worker.ProcesarPendientes(CancellationToken.None);Check(FalsoCorreo.Enviados.Count==1,"Worker envía una vez con transporte simulado");Check(FalsoCorreo.Enviados[0].Mensaje.Contains("Puedes pagar ambas"),"Mensaje permite elegir concepto");}
 db.ChangeTracker.Clear();var licencia=new ContratoLicencia(1,Guid.NewGuid(),empresa,1,"mensual",hoy.AddDays(-1),hoy.AddDays(10),10,["contabilidad"]);db.Add(new LicenciaEmpresa{EmpresaId=empresa,Revision=1,DocumentoJson=JsonSerializer.Serialize(PoliticaLicencia.Firmar(licencia,rsa),PoliticaLicencia.Json)});await db.SaveChangesAsync();
 Token(user);Check((await client.GetAsync(url+"/estudiantes")).StatusCode==HttpStatusCode.Forbidden,"Licencia sin Educación bloquea el módulo");
 await RecordatoriosEducacion.Sincronizar(db,cfg,CancellationToken.None,reloj.AddDays(2));Check(!await db.Set<EduAviso>().AnyAsync(x=>x.Fecha==RecordatoriosEducacion.Fecha(reloj.AddDays(2))),"Licencia sin módulo impide nuevos avisos automáticos");
  Token(owner);db.LicenciasEmpresa.RemoveRange(await db.LicenciasEmpresa.ToListAsync());await db.SaveChangesAsync();
 var perReq=new PeriodoEducacionRequest(manualId,"Semestre de prueba","Semestre",new(hoy.Year,1,1),new(hoy.Year,6,30),925,300,650,"Matemática\nAdministración");
 var per=await Post("/periodos",perReq);var perId=per.GetProperty("id").GetGuid();
 var per2=await Post("/periodos",perReq with{Nombre="Trimestre de prueba",Tipo="Trimestre",Inicio=new(hoy.Year,7,1),Fin=new(hoy.Year,9,30),Mensualidad=1000,Cursos="Contabilidad"});var per2Id=per2.GetProperty("id").GetGuid();
 Check(per2.GetProperty("mensualidad").GetDecimal()==1000,"Períodos de la misma carrera mantienen tarifas y cursos distintos");
 var acad=await Post("/estudiantes",new EstudianteEducacionRequest("000123","Estudiante académico","Programa alterado","academico@example.test","",true,false,manualId,perId));var acadId=acad.GetProperty("id").GetGuid();
 Check(acad.GetProperty("codigo").GetString()=="000123"&&acad.GetProperty("programa").GetString()=="Administración","Carnet conserva ceros y carrera determina el programa");
 Check((await client.PostAsJsonAsync(url+"/estudiantes",new EstudianteEducacionRequest("EXTRA","Inválido","","","",true,false,Guid.NewGuid(),perId))).StatusCode==HttpStatusCode.BadRequest,"Rechaza período vinculado a otra carrera");
 var mesAcad=new DateOnly(hoy.Year,2,1);
 var insReq=new CargoEducacionRequest(acadId,mesAcad,300,Guid.NewGuid(),"Inscripcion",perId,mesAcad.AddDays(10));var ins=await Post("/cargos",insReq);
 var grad=await Post("/cargos",insReq with{Concepto="Graduacion",SolicitudId=Guid.NewGuid(),Mensualidad=650});
 var mensual=await Post("/cargos",new CargoEducacionRequest(acadId,mesAcad,925,Guid.NewGuid(),"Mensualidad",perId));
 Check(ins.GetProperty("concepto").GetString()=="Inscripcion"&&grad.GetProperty("concepto").GetString()=="Graduacion","Mensualidad, inscripción y graduación pueden coexistir en el mismo mes");
 var insEntity=await db.Set<EduCargo>().SingleAsync(x=>x.Id==ins.GetProperty("id").GetGuid());
 Check(SaldoEducacion.Calcular(insEntity,[],new(hoy.Year,12,31)).Mora==0,"Cargos únicos no generan mora aunque estén vencidos");
 Check((await client.PostAsJsonAsync(url+"/cargos",insReq with{SolicitudId=Guid.NewGuid(),Mes=mesAcad.AddMonths(1),Vencimiento=mesAcad.AddMonths(1).AddDays(10)})).StatusCode==HttpStatusCode.BadRequest,"No duplica inscripción en el mismo período aunque cambie de mes");
 Check((await Post("/cargos",insReq)).GetProperty("id").GetGuid()==ins.GetProperty("id").GetGuid(),"Reintentar cargo único conserva el mismo asiento");
 Check((await client.PostAsJsonAsync(url+"/cargos",insReq with{SolicitudId=Guid.NewGuid(),PeriodoId=null})).StatusCode==HttpStatusCode.BadRequest,"Un cargo único requiere período académico");
 var ins2=await Post("/cargos",insReq with{SolicitudId=Guid.NewGuid(),PeriodoId=per2Id,Mes=new(hoy.Year,7,1),Vencimiento=new(hoy.Year,7,16)});
 Check(ins2.GetProperty("id").GetGuid()!=ins.GetProperty("id").GetGuid(),"Permite una inscripción nueva en otro período");
 Check((await client.PostAsJsonAsync(url+"/cargos",new CargoEducacionRequest(acadId,new(hoy.Year,8,1),925,Guid.NewGuid(),"Mensualidad",perId))).StatusCode==HttpStatusCode.BadRequest,"No genera mensualidad fuera de las fechas del período");
 var perBefore=await db.Set<EduPeriodo>().AsNoTracking().SingleAsync(x=>x.Id==perId);
 var edit=perReq with{Mensualidad=950,Cursos="Curso revisado",Version=perBefore.Version};Check((await client.PutAsJsonAsync(url+"/periodos/"+perId,edit)).IsSuccessStatusCode,"Permite actualizar la tarifa para cargos nuevos");
 Check((await db.Set<EduCargo>().AsNoTracking().SingleAsync(x=>x.Id==mensual.GetProperty("id").GetGuid())).Mensualidad==925,"Cambiar tarifa no altera cargos históricos");
 Check((await client.PutAsJsonAsync(url+"/periodos/"+perId,edit)).StatusCode==HttpStatusCode.Conflict,"Protege edición simultánea de períodos");
 var futuro=new EduCargo{EmpresaId=empresa,Mes=hoy.AddMonths(2),Vencimiento=hoy.AddMonths(2),Mensualidad=200,Concepto="Inscripcion"};
 Check(SolvenciaEducacion.Calcular([futuro],[],hoy).Estado=="Solvente","Cuotas futuras no impiden solvencia");
 var vencidoCargo=new EduCargo{EmpresaId=empresa,Mes=new(hoy.Year,1,1),Vencimiento=hoy.AddDays(-1),Mensualidad=200,Concepto="Inscripcion"};
 Check(SolvenciaEducacion.Calcular([vencidoCargo],[],hoy).Estado=="Insolvente","Deuda vencida determina insolvencia aunque no genere mora");
 var moraCargo=new EduCargo{EmpresaId=empresa,Mes=new(hoy.Year,1,1),Mensualidad=200};var pagoPrincipal=new EduPago{EmpresaId=empresa,CargoId=moraCargo.Id,Fecha=new(hoy.Year,1,18),Mensualidad=200};
 Check(SolvenciaEducacion.Calcular([moraCargo,futuro],[pagoPrincipal],new(hoy.Year,1,19)).Estado=="Mora pendiente","Principal liquidado con mora pendiente tiene estado diferenciado");
 var listado=await client.GetFromJsonAsync<JsonElement>(url+"/solvencias?buscar=000123");Check(listado!.GetArrayLength()==1&&listado[0].GetProperty("solvencia").GetProperty("estado").GetString()=="Insolvente","Listado de solvencias filtra por carnet");
 Dictionary<string,string> F(params string[] pares){var d=new Dictionary<string,string>();for(var i=0;i<pares.Length;i+=2)d.Add(pares[i],pares[i+1]);return d;}
 var cargaEst=new CargaCatalogoRequest([F("carnet","000999","nombre","Importado ejemplo","carrera","","correo","importado@example.test")]);var revEst=await Post("/estudiantes/revisar-importacion",cargaEst);
 Check(revEst.GetProperty("crear").GetInt32()==1&&!await db.Set<EduEstudiante>().AnyAsync(x=>x.Codigo=="000999"),"Revisar estudiantes no guarda ni genera cargos");
 var beforeImport=await db.Set<EduCargo>().CountAsync();await Post("/estudiantes/importar",cargaEst with{Huella=revEst.GetProperty("huella").GetString()});
 Check(await db.Set<EduEstudiante>().AnyAsync(x=>x.Codigo=="000999"&&!x.RecibirRecordatorios)&&await db.Set<EduCargo>().CountAsync()==beforeImport,"Carga masiva conserva carnet y no activa correos sin autorización");
 Check((await Post("/estudiantes/revisar-importacion",cargaEst)).GetProperty("crear").GetInt32()==0,"Reimportar carnet no duplica estudiante");
 var repetidos=await Post("/estudiantes/revisar-importacion",new CargaCatalogoRequest([F("carnet","REPETIDO","nombre","Uno"),F("carnet","REPETIDO","nombre","Dos")]));Check(repetidos.GetProperty("filas")[1].GetProperty("error").GetString()!="","Importación marca carnet repetido");
 var cuentasUrl=$"/api/empresas/{empresa}/cuentas-contables";
 async Task<JsonElement> CuentaPost(string ruta,CargaCatalogoRequest datos){var resp=await client.PostAsJsonAsync(cuentasUrl+ruta,datos);if(!resp.IsSuccessStatusCode)throw new Exception("Importación cuentas: "+await resp.Content.ReadAsStringAsync());return await resp.Content.ReadFromJsonAsync<JsonElement>();}
 var cargaCuentas=new CargaCatalogoRequest([F("codigo","ZZ-02","nombre","Detalle externo","tipo","Activo","padre","ZZ-01"),F("codigo","ZZ-01","nombre","Agrupador externo","tipo","Activo","padre","")]);var revC=await CuentaPost("/revisar-importacion",cargaCuentas);
 Check(revC.GetProperty("filas").EnumerateArray().All(f=>f.GetProperty("error").GetString()=="")&&!await db.CuentasContables.AnyAsync(x=>x.Codigo=="ZZ-01"),"Revisa nomenclatura externa con padre después de la subcuenta");
 await CuentaPost("/importar",cargaCuentas with{Huella=revC.GetProperty("huella").GetString()});var padreImport=await db.CuentasContables.SingleAsync(x=>x.Codigo=="ZZ-01");
 Check(await db.CuentasContables.AnyAsync(x=>x.Codigo=="ZZ-02"&&x.CuentaPadreId==padreImport.Id),"Importación contable conserva códigos y jerarquía");
 Check((await CuentaPost("/revisar-importacion",cargaCuentas)).GetProperty("crear").GetInt32()==0,"Reimportar plan no duplica cuentas ni modifica existentes");
 var ciclo=await CuentaPost("/revisar-importacion",new([F("codigo","CICLO1","nombre","A","tipo","Activo","padre","CICLO2"),F("codigo","CICLO2","nombre","B","tipo","Activo","padre","CICLO1")]));Check(ciclo.GetProperty("filas").EnumerateArray().All(x=>x.GetProperty("error").GetString()!=""),"Rechaza ciclos en plan de cuentas");
 var modif=await CuentaPost("/revisar-importacion",new([F("codigo","ZZ-01","nombre","Nombre distinto","tipo","Activo")]));Check(modif.GetProperty("filas")[0].GetProperty("error").GetString()!="","No sobrescribe nomenclatura existente");
 Token(user);Check((await client.PostAsJsonAsync(cuentasUrl+"/importar",cargaCuentas)).StatusCode==HttpStatusCode.Forbidden,"Importación contable requiere permiso de crear cuentas");
 Check((await client.PostAsJsonAsync(url+"/estudiantes/importar",cargaEst)).StatusCode==HttpStatusCode.Forbidden,"Importación estudiantil requiere permiso de administrar estudiantes");Token(owner);

 var onePayment=await Post("/pagos",new PagoEducacionRequest(ins.GetProperty("id").GetGuid(),Guid.NewGuid(),50,0,Guid.Empty,"Efectivo","Abono inscripción"));
 Check(onePayment.GetProperty("saldoMensualidadDespues").GetDecimal()==250&&onePayment.GetProperty("saldoMoraDespues").GetDecimal()==0,"Cobra inscripción con abonos y recibo sin mora");
 var revFallida=await CuentaPost("/revisar-importacion",new([F("codigo","SIN-PADRE","nombre","Inválida","tipo","Activo","padre","NOEXISTE"),F("codigo","NUEVA-OK","nombre","Correcta","tipo","Activo")]));
 var loteFallido=new CargaCatalogoRequest([F("codigo","SIN-PADRE","nombre","Inválida","tipo","Activo","padre","NOEXISTE"),F("codigo","NUEVA-OK","nombre","Correcta","tipo","Activo")],revFallida.GetProperty("huella").GetString());
 Check((await client.PostAsJsonAsync(cuentasUrl+"/importar",loteFallido)).StatusCode==HttpStatusCode.BadRequest&&!await db.CuentasContables.AnyAsync(x=>x.Codigo=="NUEVA-OK"),"Un error impide guardar parcialmente el plan de cuentas");
 var cStale=new CargaCatalogoRequest([F("codigo","STALE","nombre","Pendiente","tipo","Activo")]);var rStale=await CuentaPost("/revisar-importacion",cStale);db.Add(C("CAMBIO",TipoCuenta.Activo));await db.SaveChangesAsync();
 Check((await client.PostAsJsonAsync(cuentasUrl+"/importar",cStale with{Huella=rStale.GetProperty("huella").GetString()})).StatusCode==HttpStatusCode.Conflict,"Cambiar el catálogo exige nueva revisión del archivo");
 var badStudent=new CargaCatalogoRequest([F("carnet","BULK-OK","nombre","Válido"),F("carnet","BULK-BAD","nombre","Inválido","correo","correo incorrecto")]);var rBad=await Post("/estudiantes/revisar-importacion",badStudent);
 Check((await client.PostAsJsonAsync(url+"/estudiantes/importar",badStudent with{Huella=rBad.GetProperty("huella").GetString()})).StatusCode==HttpStatusCode.BadRequest&&!await db.Set<EduEstudiante>().AnyAsync(x=>x.Codigo=="BULK-OK"),"No importa parcialmente estudiantes con correo inválido");
 Check((await client.GetAsync($"/api/empresas/{otra}/educacion/solvencias")).StatusCode==HttpStatusCode.Forbidden,"Solvencias no expone datos de otra institución");
 db.Add(new ImagenEmpresa{EmpresaId=empresa,DataUrl="data:image/png;base64,"+Convert.ToBase64String(await File.ReadAllBytesAsync(Path.Combine(repoPrueba,"frontend/sistema-contable/src/assets/kensei-symbol.png")))});await db.SaveChangesAsync();
 Directory.CreateDirectory("outputs/ReportesEducacion");
 foreach(var (formato,documentId) in new[]{("SolvenciaEducacion",acadId),("EstadoCuentaEducacion",acadId),("ReciboEducacion",onePayment.GetProperty("id").GetGuid())}){
  var resp=await client.GetAsync($"/api/empresas/{empresa}/reportes/{formato}?id={documentId}");Check(resp.IsSuccessStatusCode,"Genera "+formato+" con formato editable");var pdf=await resp.Content.ReadFromJsonAsync<JsonElement>();var bytes=Convert.FromBase64String(pdf.GetProperty("pdfBase64").GetString()!);Check(Encoding.ASCII.GetString(bytes).StartsWith("%PDF"),"PDF válido "+formato);await File.WriteAllBytesAsync("outputs/ReportesEducacion/"+formato+".pdf",bytes);
 }
 Check((await client.GetAsync($"/api/empresas/{empresa}/reportes/SolvenciaEducacion?id={Guid.NewGuid()}")).StatusCode==HttpStatusCode.NotFound,"Reporte no acepta identificador de estudiante ajeno o inexistente");
 Token(user);Check((await client.GetAsync($"/api/empresas/{empresa}/reportes/EstadoCuentaEducacion?id={acadId}")).IsSuccessStatusCode,"Permiso de consulta permite exportar estado de cuenta");
 var permisoEdu=await db.Permisos.SingleAsync(x=>x.Codigo=="educacion.ver");db.RolPermisos.RemoveRange(await db.RolPermisos.Where(x=>x.RolId==rol.Id&&x.PermisoId==permisoEdu.Id).ToListAsync());await db.SaveChangesAsync();Check((await client.GetAsync($"/api/empresas/{empresa}/reportes/SolvenciaEducacion?id={acadId}")).StatusCode==HttpStatusCode.Forbidden,"Reporte requiere permiso de Educación vigente");Token(owner);
 Console.WriteLine($"COMPLETADO: {checks} comprobaciones. Sin envíos reales.");
}finally{await app.StopAsync();await db.Database.EnsureDeletedAsync();Console.WriteLine("Base temporal eliminada.");}

sealed class FalsoCorreo:ICorreoTransporte{
 public static readonly List<(string Destino,string Mensaje)> Enviados=[];
 public Task Probar(CuentaCorreo c,CancellationToken ct)=>Task.CompletedTask;
 public Task Enviar(CuentaCorreo c,CorreoProgramado e,CancellationToken ct){Enviados.Add((e.Destinatario,e.Mensaje));return Task.CompletedTask;}
}











