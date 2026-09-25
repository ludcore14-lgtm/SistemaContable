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

var database = "SistemaContable_KardexTests_" + Guid.NewGuid().ToString("N");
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
await using var app = builder.Build(); app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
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


    var path = root + $"/kardex?articuloId={articulo.Id}&desde=2026-09-21&hasta=2026-09-22";
    await Status(await client.GetAsync(path), HttpStatusCode.Unauthorized, "Kardex exige sesión");
    client.DefaultRequestHeaders.Authorization = new("Bearer", (await Login("oper"))["token"]!.GetValue<string>());
    await Status(await client.GetAsync(path), HttpStatusCode.Forbidden, "Kardex exige permiso de movimientos");
    var ver = await db.Permisos.SingleAsync(x => x.Codigo == CatalogoPermisos.InventarioMovimientosVer);
    db.RolPermisos.Add(new RolPermiso { RolId = rol.Id, PermisoId = ver.Id }); await db.SaveChangesAsync();
    DateTimeOffset Fecha(int dia, int hora = 0) => new(2026, 9, dia, hora, 0, 0, TimeSpan.FromHours(-6));
    MovimientoInventario Mov(string tipo, decimal n, Guid? origen, Guid? destino, DateTimeOffset fecha, bool ajuste = false) => new() {
        EmpresaId = empresa.Id, ArticuloId = articulo.Id, UsuarioId = usuario.Id, UsuarioNombre = "admin", SolicitudId = Guid.NewGuid(),
        Tipo = tipo, Cantidad = n, BodegaOrigenId = origen, BodegaDestinoId = destino, SaldoOrigen = origen.HasValue ? 0m : null,
        SaldoDestino = destino.HasValue ? 0m : null, Motivo = "Prueba Kardex", Referencia = "TEST", CreatedAtUtc = fecha, EsAjuste = ajuste
    };
    db.MovimientosInventario.AddRange(Mov("Entrada", 10, null, central.Id, Fecha(20,23)), Mov("Traslado", 3, central.Id, tienda.Id, Fecha(21), true),
        Mov("Salida", 2, tienda.Id, null, Fecha(22,23)), Mov("Entrada", 4, null, central.Id, Fecha(23)));
    db.ExistenciasInventario.AddRange(new ExistenciaInventario { EmpresaId = empresa.Id, ArticuloId = articulo.Id, BodegaId = central.Id, Cantidad = 11 }, new ExistenciaInventario { EmpresaId = empresa.Id, ArticuloId = articulo.Id, BodegaId = tienda.Id, Cantidad = 1 });
    await db.SaveChangesAsync();
    // Ajustar fechas solamente en la base temporal: SaveChanges sella la fecha real del servidor.
    await db.MovimientosInventario.Where(x => x.Tipo == "Entrada" && x.Cantidad == 10).ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAtUtc, Fecha(20,23)));
    await db.MovimientosInventario.Where(x => x.Tipo == "Traslado").ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAtUtc, Fecha(21)));
    await db.MovimientosInventario.Where(x => x.Tipo == "Salida").ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAtUtc, Fecha(22,23)));
    await db.MovimientosInventario.Where(x => x.Tipo == "Entrada" && x.Cantidad == 4).ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAtUtc, Fecha(23)));
    async Task<JsonObject> Get(string url) { var response = await client.GetAsync(url); await Status(response, HttpStatusCode.OK, "Consulta autorizada"); return (await response.Content.ReadFromJsonAsync<JsonObject>())!; }
    var all = await Get(path);
    Pass(all["saldoInicial"]!.GetValue<decimal>() == 10 && all["entradas"]!.GetValue<decimal>() == 3 && all["salidas"]!.GetValue<decimal>() == 5 && all["saldoFinal"]!.GetValue<decimal>() == 8, "Límites locales, saldo inicial y traslado neto cero");
    Pass(all["existenciaActual"]!.GetValue<decimal>() == 12 && all["conciliado"]!.GetValue<bool>(), "Conciliación incluye movimientos posteriores al cierre");
    Pass(all["items"]!.AsArray()[0]!["esAjuste"]!.GetValue<bool>() && all["items"]!.AsArray()[0]!["usuario"]!.GetValue<string>() == "admin", "Conserva ajuste y auditoría");
    var c = await Get(path + $"&bodegaId={central.Id}");
    Pass(c["saldoInicial"]!.GetValue<decimal>() == 10 && c["saldoFinal"]!.GetValue<decimal>() == 7 && c["salidas"]!.GetValue<decimal>() == 3, "Origen del traslado cuenta salida");
    var t = await Get(path + $"&bodegaId={tienda.Id}");
    Pass(t["saldoInicial"]!.GetValue<decimal>() == 0 && t["saldoFinal"]!.GetValue<decimal>() == 1 && t["entradas"]!.GetValue<decimal>() == 3, "Destino del traslado cuenta entrada");
    var vacio = await Get(root + $"/kardex?articuloId={articulo.Id}&desde=2026-09-24&hasta=2026-09-24");
    Pass(vacio["total"]!.GetValue<int>() == 0 && vacio["saldoInicial"]!.GetValue<decimal>() == 12 && vacio["saldoFinal"]!.GetValue<decimal>() == 12, "Período sin movimientos conserva saldo previo");
    await Status(await client.GetAsync(path + "&pagina=0"), HttpStatusCode.BadRequest, "Rechaza página inválida");
    await Status(await client.GetAsync(root + $"/kardex?articuloId={articulo.Id}&desde=2026-09-23&hasta=2026-09-21"), HttpStatusCode.BadRequest, "Rechaza rango invertido");
    await Status(await client.GetAsync(root + "/kardex"), HttpStatusCode.BadRequest, "Exige artículo y fechas");
    await Status(await client.GetAsync(path + $"&bodegaId={ajena.Id}"), HttpStatusCode.BadRequest, "Rechaza bodega de otra empresa");
    await Status(await client.GetAsync(path.Replace(articulo.Id.ToString(), Guid.NewGuid().ToString())), HttpStatusCode.BadRequest, "Rechaza artículo ajeno o inexistente");
    await Status(await client.GetAsync(path.Replace(empresa.Id.ToString(), otra.Id.ToString())), HttpStatusCode.Forbidden, "Aislamiento de empresa por sesión");
    await db.ExistenciasInventario.Where(x => x.ArticuloId == articulo.Id && x.BodegaId == central.Id).ExecuteUpdateAsync(x => x.SetProperty(e => e.Cantidad, 12));
    var diferencia = await Get(path);
    Pass(!diferencia["conciliado"]!.GetValue<bool>() && diferencia["diferencia"]!.GetValue<decimal>() == 1, "Detecta saldo heredado no respaldado por movimientos");
    for (int i = 0; i < 51; i++) { db.MovimientosInventario.Add(Mov("Entrada", 1, null, central.Id, Fecha(22))); await db.SaveChangesAsync(); }
    await db.MovimientosInventario.Where(x => x.Tipo == "Entrada" && x.Cantidad == 1).ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAtUtc, Fecha(22)));
    var page1 = await Get(path); var page2 = await Get(path + "&pagina=2");
    Pass(page1["items"]!.AsArray().Count == 50 && page2["items"]!.AsArray().Count == 3 && page2["total"]!.GetValue<int>() == 53, "Paginación de 50 movimientos");
    Pass(page2["items"]!.AsArray()[0]!["saldo"]!.GetValue<decimal>() == 60 && page2["saldoFinal"]!.GetValue<decimal>() == 59, "Saldo acumulado continúa entre páginas y totales cubren todo el período");
    Pass(page1["items"]!.AsArray().Select(x => x!["numero"]!.GetValue<long>()).Distinct().Count() == 50, "Fechas iguales conservan orden estable por número");
    var sinHistoria = await Get(path.Replace(articulo.Id.ToString(), articulo2.Id.ToString()));
    Pass(sinHistoria["saldoInicial"]!.GetValue<decimal>() == 0 && sinHistoria["saldoFinal"]!.GetValue<decimal>() == 0 && sinHistoria["conciliado"]!.GetValue<bool>(), "Artículo sin historial devuelve saldos cero");
    var fraccion = Mov("Entrada", .0001m, null, central.Id, Fecha(22));
    db.MovimientosInventario.Add(fraccion); await db.SaveChangesAsync();
    await db.MovimientosInventario.Where(x => x.Id == fraccion.Id).ExecuteUpdateAsync(x => x.SetProperty(m => m.CreatedAtUtc, Fecha(22)));
    var decimales = await Get(path);
    Pass(decimales["saldoFinal"]!.GetValue<decimal>() == 59.0001m, "Conserva precisión de cuatro decimales");
    var countAntesConsulta = await db.MovimientosInventario.CountAsync();
    var saldoAntesConsulta = await db.ExistenciasInventario.SumAsync(x => x.Cantidad);
    await Get(path);
    Pass(await db.MovimientosInventario.CountAsync() == countAntesConsulta && await db.ExistenciasInventario.SumAsync(x => x.Cantidad) == saldoAntesConsulta, "Consulta no modifica movimientos ni existencias");
    await db.RolPermisos.Where(x => x.RolId == rol.Id && x.PermisoId == ver.Id).ExecuteDeleteAsync();
    await Status(await client.GetAsync(path), HttpStatusCode.Forbidden, "Revocación del permiso aplica de inmediato");
    Console.WriteLine($"COMPLETADO: {passed} comprobaciones Kardex.");
}
finally { await app.StopAsync(); await db.Database.EnsureDeletedAsync(); }
