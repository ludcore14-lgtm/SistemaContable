using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;

var database = "SistemaContable_AsientosMonedaTests_" + Guid.NewGuid().ToString("N");
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB", InitialCatalog = database, IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
var key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
var password = Environment.GetEnvironmentVariable("SISTEMA_TEST_PASSWORD") ?? Guid.NewGuid().ToString("N") + "A!";
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders(); builder.WebHost.UseUrls(args.Contains("--preview") ? "http://127.0.0.1:5088" : "http://127.0.0.1:0");
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://127.0.0.1:5181").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddApplicationServices();

builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<JwtSettings>>(Microsoft.Extensions.Options.Options.Create(new JwtSettings { Key = key, Issuer = "tests", Audience = "tests", ExpirationMinutes = 10 }));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidIssuer = "tests", ValidateAudience = true, ValidAudience = "tests", ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), ValidateLifetime = true });
builder.Services.AddAuthorization(o => o.AddPolicy("SuperUsuario", p => p.RequireAuthenticatedUser().RequireClaim("esSuperUsuario", "true")));
builder.Services.AddScoped<AccesoAplicacionFilter>();
builder.Services.AddControllers(o => o.Filters.AddService<AccesoAplicacionFilter>()).AddApplicationPart(typeof(AuthController).Assembly);
await using var app = builder.Build(); app.UseMiddleware<SistemaContable.Api.Middleware.ExceptionHandlingMiddleware>(); app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
int passed = 0;
void Pass(bool result, string name) { if (!result) throw new Exception(name); Console.WriteLine($"PASS {++passed}: {name}"); }
try
{
    await db.Database.MigrateAsync();
    var empresa = new Empresa { Nombre = "Bodegas de prueba" }; var otra = new Empresa { Nombre = "Empresa ajena" };
    var usuario = new Usuario { Nombre = "Administrador de prueba", NombreUsuario = "admin", PasswordHash = new PasswordService().HashPassword(password), EsSuperUsuario = true };
    var normal = new Usuario { Nombre = "Operador", NombreUsuario = "oper", PasswordHash = new PasswordService().HashPassword(password) };
    var unidad = new UnidadMedida { EmpresaId = empresa.Id, Codigo = "UND", Nombre = "Unidad" };
    var central = new Bodega { EmpresaId = empresa.Id, Codigo = "C", Nombre = "Central" };
    var tienda = new Bodega { EmpresaId = empresa.Id, Codigo = "T", Nombre = "Tienda" };
    var vacia = new Bodega { EmpresaId = empresa.Id, Codigo = "V", Nombre = "Vacía" };
    var ajena = new Bodega { EmpresaId = otra.Id, Codigo = "A", Nombre = "Ajena" };
    var articulo = new Articulo { EmpresaId = empresa.Id, Codigo = "P1", Nombre = "Producto de prueba", UnidadMedidaId = unidad.Id, BodegaPredeterminadaId = central.Id, TipoProducto = "Venta" };
    var articulo2 = new Articulo { EmpresaId = empresa.Id, Codigo = "P2", Nombre = "Otro producto", UnidadMedidaId = unidad.Id, BodegaPredeterminadaId = central.Id, TipoProducto = "Venta" };
    var link = new UsuarioEmpresa { UsuarioId = normal.Id, EmpresaId = empresa.Id, Activo = true };
    var rol = new Rol { EmpresaId = empresa.Id, Nombre = "Operador", Activo = true };
    db.AddRange(empresa, otra, usuario, normal, unidad, central, tienda, vacia, ajena, articulo, articulo2, link, rol);
    db.ArticulosBodegas.Add(new ArticuloBodega { EmpresaId = empresa.Id, ArticuloId = articulo.Id, BodegaId = central.Id });
    db.UsuarioEmpresaRoles.Add(new UsuarioEmpresaRol { UsuarioEmpresaId = link.Id, RolId = rol.Id });
    await db.SaveChangesAsync(); await new PermisoCatalogoService(db).SincronizarAsync();
    await app.StartAsync(); using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    var root = $"/api/empresas/{empresa.Id}/inventario-movimientos";
    async Task<JsonObject> Login(string nombre) => (await (await client.PostAsJsonAsync("/api/auth/login", new { nombreUsuario = nombre, password, empresaId = empresa.Id })).Content.ReadFromJsonAsync<JsonObject>())!;
    async Task Status(HttpResponseMessage response, HttpStatusCode code, string name) => Pass(response.StatusCode == code, name + $" (HTTP {(int)response.StatusCode})");


    var caja = new CuentaContable { EmpresaId=empresa.Id, Codigo="1.1", Nombre="Caja", Tipo=TipoCuenta.Activo };
    var proveedor = new CuentaContable { EmpresaId=empresa.Id, Codigo="2.1", Nombre="Proveedor", Tipo=TipoCuenta.Pasivo };
    var periodo = new PeriodoContable { EmpresaId=empresa.Id, Anio=2026, Mes=9, FechaInicio=new(2026,9,1), FechaFin=new(2026,9,30) };
    db.AddRange(caja,proveedor,periodo); await db.SaveChangesAsync();
    var url = $"/api/empresas/{empresa.Id}/asientos-contables";
    JsonObject Asiento(int numero, string moneda="USD", decimal tasa=7.63682m, decimal importe=100) => System.Text.Json.JsonSerializer.SerializeToNode(new {
        periodoContableId=periodo.Id, fecha="2026-09-25", numero, concepto="Prueba multimoneda", moneda, tipoCambio=tasa, fuenteTipoCambio="Documento", fechaTipoCambio="2026-09-25",
        detalles=new[] { new { cuentaContableId=caja.Id,debe=importe,haber=0m }, new { cuentaContableId=proveedor.Id,debe=0m,haber=importe } }
    })!.AsObject();
    await Status(await client.PostAsJsonAsync(url,Asiento(1)),HttpStatusCode.Unauthorized,"Asiento USD exige sesión");
    var token = (await Login("admin"))["token"]!.GetValue<string>();
    var normalToken = (await Login("oper"))["token"]!.GetValue<string>();
    client.DefaultRequestHeaders.Authorization=new("Bearer",normalToken);
    await Status(await client.PostAsJsonAsync(url,Asiento(1)),HttpStatusCode.Forbidden,"USD conserva permisos contables");
    client.DefaultRequestHeaders.Authorization=new("Bearer",token);
    var antigua=Asiento(1,"GTQ",1); antigua.Remove("moneda"); antigua.Remove("tipoCambio"); antigua.Remove("fuenteTipoCambio"); antigua.Remove("fechaTipoCambio");
    var r1=await client.PostAsJsonAsync(url,antigua); await Status(r1,HttpStatusCode.Created,"Cliente GTQ anterior sigue funcionando");
    var a1=(await r1.Content.ReadFromJsonAsync<JsonObject>())!;
    Pass(a1["moneda"]!.GetValue<string>()=="GTQ" && a1["detalles"]![0]!["debeOriginal"]!.GetValue<decimal>()==100,"GTQ conserva originales y tasa uno");
    var r2=await client.PostAsJsonAsync(url,Asiento(2)); await Status(r2,HttpStatusCode.Created,"Crea USD convertido a GTQ");
    var a2=(await r2.Content.ReadFromJsonAsync<JsonObject>())!;
    Pass(a2["detalles"]![0]!["debe"]!.GetValue<decimal>()==763.68m && a2["detalles"]![0]!["debeOriginal"]!.GetValue<decimal>()==100,"Conserva USD100 y GTQ763.68");
    Pass(a2["tipoCambio"]!.GetValue<decimal>()==7.63682m && a2["fechaTipoCambio"]!.GetValue<string>()=="2026-09-25" && a2["fuenteTipoCambio"]!.GetValue<string>()=="Documento","Conserva tasa fecha y fuente");
    foreach(var body in new[]{Asiento(3,"EUR"),Asiento(3,"USD",0),Asiento(3,"GTQ",7),Asiento(3,"USD",7.1234567m),Asiento(3,"USD",9999,9999999999999999.99m)})
        await Status(await client.PostAsJsonAsync(url,body),HttpStatusCode.BadRequest,"Rechaza moneda tasa o conversión inválida");
    var desfasada=Asiento(3); desfasada["fechaTipoCambio"]="2026-09-24";
    await Status(await client.PostAsJsonAsync(url,desfasada),HttpStatusCode.BadRequest,"Tasa debe corresponder a fecha contable");
    var fuente=Asiento(3); fuente["fuenteTipoCambio"]=" ";
    await Status(await client.PostAsJsonAsync(url,fuente),HttpStatusCode.BadRequest,"USD exige fuente");
    var split=Asiento(3,"USD",7.5m,0.02m);
    split["detalles"]=System.Text.Json.JsonSerializer.SerializeToNode(new[]{new{cuentaContableId=caja.Id,debe=.01m,haber=0m},new{cuentaContableId=caja.Id,debe=.01m,haber=0m},new{cuentaContableId=proveedor.Id,debe=0m,haber=.02m}});
    await Status(await client.PostAsJsonAsync(url,split),HttpStatusCode.Conflict,"Rechaza descuadre por redondeo sin alterar originales");
    Pass(await db.AsientosContables.CountAsync()==2,"Fallos no guardan asientos parciales");
    var id=a2["id"]!.GetValue<Guid>();
    var sinMoneda=Asiento(2); sinMoneda.Remove("moneda");
    await Status(await client.PutAsJsonAsync(url+"/"+id,sinMoneda),HttpStatusCode.BadRequest,"Editar USD requiere moneda explícita");
    await Status(await client.PutAsJsonAsync(url+"/"+id,Asiento(2,"USD",8)),HttpStatusCode.OK,"Edita USD con nueva tasa explícita");
    var actualizado=(await client.GetFromJsonAsync<JsonObject>(url+"/"+id))!;
    Pass(actualizado["detalles"]![0]!["debe"]!.GetValue<decimal>()==800 && actualizado["detalles"]![0]!["debeOriginal"]!.GetValue<decimal>()==100,"Edición recalcula base desde originales");
    await Status(await client.PostAsJsonAsync(url.Replace(empresa.Id.ToString(),otra.Id.ToString()),Asiento(3)),HttpStatusCode.Forbidden,"USD aislado por empresa");
    await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.Cerrado,true));
    await Status(await client.PostAsJsonAsync(url,Asiento(3)),HttpStatusCode.Conflict,"USD no omite cierre de período");
    try { await db.GetService<IMigrator>().MigrateAsync("20260925055646_AddCorreccionesCostosInventario"); throw new Exception("Debe conservar datos USD"); }
    catch(Microsoft.Data.SqlClient.SqlException ex) when(ex.Number==51004) { Pass(await db.AsientosContables.CountAsync()==2,"Reversión protege documentos USD"); }
    Console.WriteLine($"COMPLETADO: {passed} comprobaciones de asientos multimoneda.");
}
finally { await app.StopAsync(); await db.Database.EnsureDeletedAsync(); }
