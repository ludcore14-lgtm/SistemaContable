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

var database = "SistemaContable_ConsultasTests_" + Guid.NewGuid().ToString("N");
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
    var vacia = new Bodega { EmpresaId = empresa.Id, Codigo = "V", Nombre = "VacÃ­a" };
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



    var proveedor=new Proveedor{EmpresaId=empresa.Id,Codigo="PRV-1",Nombre="Proveedor consulta",Identificacion="123-X",MonedaPreferida="USD"};
    var inactivo=new Proveedor{EmpresaId=empresa.Id,Codigo="PRV-2",Nombre="Proveedor inactivo",Activo=false};
    var externo=new Proveedor{EmpresaId=otra.Id,Codigo="PRV-1",Nombre="Proveedor ajeno",Identificacion="EXTERNO"};
    db.Proveedores.AddRange(proveedor,inactivo,externo);await db.SaveChangesAsync();
    var rutas=new[]{("facturas-compra",CatalogoPermisos.FacturasCompraVer,true),("anticipos-proveedor",CatalogoPermisos.AnticiposProveedorVer,true),("pagos-proveedor",CatalogoPermisos.PagosProveedorVer,false),("notas-credito-compra",CatalogoPermisos.NotasCreditoVer,false),("estado-proveedor",CatalogoPermisos.EstadoProveedorVer,false)};
    var oper=(await Login("oper"))["token"]!.GetValue<string>();client.DefaultRequestHeaders.Authorization=new("Bearer",oper);
    foreach(var (ruta,permiso,soloActivos) in rutas) await Status(await client.GetAsync($"/api/empresas/{empresa.Id}/{ruta}/opciones"),HttpStatusCode.Forbidden,"Consulta sin permiso bloqueada: "+ruta);
    foreach(var (_,permiso,_) in rutas)db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=(await db.Permisos.SingleAsync(p=>p.Codigo==permiso)).Id});await db.SaveChangesAsync();
    foreach(var (ruta,_,soloActivos) in rutas){
      var res=await client.GetAsync($"/api/empresas/{empresa.Id}/{ruta}/opciones");await Status(res,HttpStatusCode.OK,"Consulta con permiso propio: "+ruta);
      var datos=(await res.Content.ReadFromJsonAsync<JsonObject>())!;var lista=datos["proveedores"]!.AsArray();
      Pass(lista.All(p=>p!["id"]!.GetValue<Guid>()!=externo.Id),"No expone proveedores de otra empresa: "+ruta);
      var encontrado=lista.Single(p=>p!["id"]!.GetValue<Guid>()==proveedor.Id)!;
      Pass(encontrado["codigo"]!.GetValue<string>()=="PRV-1"&&encontrado["identificacion"]!.GetValue<string>()=="123-X"&&encontrado["monedaPreferida"]!.GetValue<string>()=="USD","Datos para consultar por código, nombre y NIT: "+ruta);
      Pass(soloActivos?!lista.Any(p=>p!["id"]!.GetValue<Guid>()==inactivo.Id):lista.Any(p=>p!["id"]!.GetValue<Guid>()==inactivo.Id),"Respeta actividad según operación: "+ruta);
    }
    await Status(await client.GetAsync($"/api/empresas/{empresa.Id}/proveedores"),HttpStatusCode.Forbidden,"Consultar una operación no concede acceso al catálogo de proveedores");
    Pass(!await db.AsientosContables.AnyAsync()&&!await db.FacturasCompra.AnyAsync()&&!await db.PagosProveedor.AnyAsync(),"Consultas no crean documentos ni asientos");
    Console.WriteLine($"COMPLETADO: {passed} comprobaciones de consultas.");
}
finally { await app.StopAsync(); await db.Database.EnsureDeletedAsync(); }
