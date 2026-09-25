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

var database = "SistemaContable_ValoracionTests_" + Guid.NewGuid().ToString("N");
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB", InitialCatalog = database, IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
var key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
var password = Environment.GetEnvironmentVariable("SISTEMA_TEST_PASSWORD") ?? Guid.NewGuid().ToString("N") + "A!";
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders(); builder.WebHost.UseUrls(args.Contains("--preview") ? "http://127.0.0.1:5088" : "http://127.0.0.1:0");
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://127.0.0.1:5181").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddApplicationServices();
builder.Services.AddHttpClient<SistemaContable.Api.Services.Inventario.TipoCambioBanguatService>().ConfigurePrimaryHttpMessageHandler(() => new BanguatPruebaHandler());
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
    Task<decimal> Saldo(Guid bodega) => db.ExistenciasInventario.Where(x => x.EmpresaId == empresa.Id && x.ArticuloId == articulo.Id && x.BodegaId == bodega).Select(x => x.Cantidad).SingleOrDefaultAsync();


    var valoracion = $"/api/empresas/{empresa.Id}/inventario-valoracion";
    object Costo(decimal n, string moneda = "GTQ", decimal tipoCambio = 1m) => new { costoUnitario = n, moneda, tipoCambio };
    object Apertura(Guid id, decimal cantidad = 10, decimal costo = 2, string moneda = "USD", decimal tc = 7.5m) => new { solicitudId = id, articuloId = articulo.Id, cantidadEsperada = cantidad, costo = Costo(costo,moneda,tc), motivo = "Costo inicial documentado", referencia = "TEST" };
    object Movimiento(string tipo, decimal n, Guid? origen, Guid? destino, object? costo = null, Guid? id = null) => new { solicitudId = id ?? Guid.NewGuid(), articuloId = articulo.Id, tipo, cantidad = n, bodegaOrigenId = origen, bodegaDestinoId = destino, motivo = "Prueba costo", referencia = "TEST", costo };
    var aperturaId = Guid.NewGuid();
    await Status(await client.GetAsync(valoracion + $"?articuloId={articulo.Id}"), HttpStatusCode.Unauthorized, "Consulta de costos exige sesión");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId)), HttpStatusCode.Unauthorized, "Apertura exige sesión");
    var adminToken = (await Login("admin"))["token"]!.GetValue<string>();
    var regularToken = (await Login("oper"))["token"]!.GetValue<string>();
    client.DefaultRequestHeaders.Authorization = new("Bearer", regularToken);
    await Status(await client.GetAsync(valoracion + $"?articuloId={articulo.Id}"), HttpStatusCode.Forbidden, "Costos requieren permiso propio");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId)), HttpStatusCode.Forbidden, "Sin permiso no abre valoración");
    var cambioUrl = $"/api/empresas/{empresa.Id}/inventario-tipo-cambio";
    await Status(await client.GetAsync(cambioUrl), HttpStatusCode.Forbidden, "Tasa requiere permiso de inventario");
    var permiso = await db.Permisos.SingleAsync(x => x.Codigo == CatalogoPermisos.InventarioValoracionVer);
    db.RolPermisos.Add(new RolPermiso { RolId = rol.Id, PermisoId = permiso.Id }); await db.SaveChangesAsync();
    await Status(await client.GetAsync(valoracion + $"?articuloId={articulo.Id}"), HttpStatusCode.OK, "Ver permite consultar sin otros permisos");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId)), HttpStatusCode.Forbidden, "Ver no permite apertura");
    var cambioHttp = await client.GetFromJsonAsync<JsonObject>(cambioUrl);
    Pass(cambioHttp!["tipoCambio"]!.GetValue<decimal>() == 7.63682m, "Permiso de valoración permite consultar tasa por HTTP");
    await Status(await client.GetAsync(cambioUrl.Replace(empresa.Id.ToString(),otra.Id.ToString())), HttpStatusCode.Forbidden, "Tasa respeta empresa de sesión");
    client.DefaultRequestHeaders.Authorization = new("Bearer", adminToken);
    await Status(await client.PostAsJsonAsync(root, Movimiento("Entrada", 10, null, central.Id)), HttpStatusCode.OK, "Movimiento previo a valoración conserva funcionamiento");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Entrada", 1, null, central.Id, Costo(10))), HttpStatusCode.Conflict, "No acepta costos antes de apertura");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId, cantidad: 9)), HttpStatusCode.Conflict, "Apertura exige existencia vigente");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId, tc: 0)), HttpStatusCode.BadRequest, "Tipo de cambio cero rechazado");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId, moneda: "GTQ")), HttpStatusCode.BadRequest, "GTQ exige tipo de cambio 1");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId, costo: -1)), HttpStatusCode.BadRequest, "Costo negativo rechazado");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId, costo: 2.00001m)), HttpStatusCode.BadRequest, "Costo con cinco decimales rechazado");
    Pass(new SistemaContable.Api.DTOs.Inventario.CostoInventarioInput(1.2345m, "USD", 7.63682m).EnQuetzales() == 9.4277m, "Conversión redondea a cuatro decimales");
    string XmlCambio(string fecha, string tasa) => $"<root xmlns=\"http://www.banguat.gob.gt/variables/ws/\"><VarDolar><fecha>{fecha}</fecha><referencia>{tasa}</referencia></VarDolar></root>";
    var hoy = new DateOnly(2026,9,24);
    var tasaDia = System.Text.Json.JsonSerializer.SerializeToNode(SistemaContable.Api.Services.Inventario.TipoCambioBanguatService.Interpretar(XmlCambio("24/09/2026", "7.63682"), hoy))!;
    Pass(tasaDia["tipoCambio"]!.GetValue<decimal>() == 7.63682m, "Banguat conserva precisión de tasa oficial");
    foreach (var xml in new[] { XmlCambio("23/09/2026", "7.6"), XmlCambio("25/09/2026", "7.6"), XmlCambio("24/09/2026", "0"), XmlCambio("24/09/2026", "texto") }) {
        bool rechazada = false;
        try { SistemaContable.Api.Services.Inventario.TipoCambioBanguatService.Interpretar(xml, hoy); } catch (InvalidOperationException) { rechazada = true; }
        Pass(rechazada, "Banguat rechaza fecha o tasa no utilizable");
    }
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId)), HttpStatusCode.OK, "Apertura USD convierte a GTQ");
    async Task<(decimal Cantidad, decimal Valor)> Estado() { var v = await db.ValoracionesInventario.AsNoTracking().SingleAsync(x => x.ArticuloId == articulo.Id); return (v.CantidadValorada,v.ValorTotal); }
    Pass(await Estado() == (10m,150m) && await Saldo(central.Id) == 10m, "Apertura valora sin modificar cantidades");
    var apertura = await db.ValoracionesInventario.AsNoTracking().SingleAsync();
    Pass(apertura.Moneda == "GTQ" && apertura.MonedaDocumento == "USD" && apertura.TipoCambio == 7.5m && apertura.CostoDocumento == 2m && apertura.UsuarioId == usuario.Id, "Conserva moneda, cambio, costo y autor");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId)), HttpStatusCode.OK, "Apertura idempotente");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(aperturaId, tc: 8)), HttpStatusCode.Conflict, "Reintento con cambio distinto rechazado");
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", Apertura(Guid.NewGuid())), HttpStatusCode.Conflict, "No permite segunda apertura");
    var antes = await db.MovimientosInventario.CountAsync();
    await Status(await client.PostAsJsonAsync(root, Movimiento("Entrada", 10, null, central.Id)), HttpStatusCode.BadRequest, "Artículo valorado exige costo en entradas");
    Pass(await Estado() == (10m,150m) && await Saldo(central.Id) == 10 && await db.MovimientosInventario.CountAsync() == antes, "Fallo de costo revierte inventario y auditoría");
    var idEntrada = Guid.NewGuid();
    var entrada = Movimiento("Entrada",10,null,central.Id,Costo(25),idEntrada);
    await Status(await client.PostAsJsonAsync(root, entrada), HttpStatusCode.OK, "Entrada GTQ actualiza promedio");
    Pass(await Estado() == (20m,400m), "Promedio ponderado 20 GTQ");
    await Status(await client.PostAsJsonAsync(root, entrada), HttpStatusCode.OK, "Reintento no duplica valores");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Entrada",10,null,central.Id,Costo(26),idEntrada)), HttpStatusCode.Conflict, "Reintento compara costo");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Salida",5,central.Id,null,Costo(1))), HttpStatusCode.BadRequest, "Salida no admite costo manual");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Salida",5,central.Id,null)), HttpStatusCode.OK, "Salida usa promedio");
    Pass(await Estado() == (15m,300m), "Salida descuenta 100 GTQ");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Traslado",3,central.Id,tienda.Id)), HttpStatusCode.OK, "Traslado valorado");
    Pass(await Estado() == (15m,300m), "Traslado conserva valor y cantidad total");
    var ajustes = $"/api/empresas/{empresa.Id}/inventario-ajustes";
    await Status(await client.PostAsJsonAsync(ajustes, new { solicitudId = Guid.NewGuid(), articuloId = articulo.Id, bodegaId = central.Id, cantidadNueva = 15m, motivo = "Conteo", costo = Costo(30) }), HttpStatusCode.OK, "Ajuste positivo incorpora costo documentado");
    Pass(await Estado() == (18m,390m), "Ajuste actualiza promedio y valor");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Salida",15,central.Id,null)), HttpStatusCode.OK, "Salida parcial con promedio móvil");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Salida",3,tienda.Id,null)), HttpStatusCode.OK, "Salida final consume residuo de redondeo");
    Pass(await Estado() == (0m,0m), "Agotamiento deja cantidad y valor cero");
    await Status(await client.PostAsJsonAsync(root, Movimiento("Entrada",1,null,central.Id,Costo(10,"USD",7.8m))), HttpStatusCode.OK, "Nueva entrada USD después de agotamiento");
    Pass(await Estado() == (1m,78m), "Nueva existencia usa nuevo cambio documentado");
    var repetida = Movimiento("Entrada",1,null,central.Id,Costo(10,"USD",7.8m));
    var simultaneas = await Task.WhenAll(client.PostAsJsonAsync(root,repetida),client.PostAsJsonAsync(root,repetida));
    Pass(simultaneas.All(x => x.StatusCode == HttpStatusCode.OK) && await Estado() == (2m,156m), "Reintentos simultáneos no duplican cantidades ni valores");
    var consulta = (await client.GetFromJsonAsync<JsonObject>(valoracion + $"?articuloId={articulo.Id}"))!;
    Pass(consulta["conciliado"]!.GetValue<bool>() && consulta["costoPromedio"]!.GetValue<decimal>() == 78 && consulta["total"]!.GetValue<int>() == 8, "Consulta concilia y conserva historial valorado");
    await Status(await client.GetAsync(valoracion.Replace(empresa.Id.ToString(),otra.Id.ToString()) + $"?articuloId={articulo.Id}"), HttpStatusCode.Forbidden, "Costos aislados por empresa");
    await db.ExistenciasInventario.Where(x => x.ArticuloId == articulo.Id && x.BodegaId == central.Id).ExecuteUpdateAsync(x => x.SetProperty(v => v.Cantidad,3));
    await Status(await client.PostAsJsonAsync(root, Movimiento("Salida",1,central.Id,null)), HttpStatusCode.Conflict, "Bloquea operaciones si cantidad valorada diverge");
    try {
        await db.GetService<IMigrator>().MigrateAsync("20260922191041_AddEsAjusteMovimientoInventario");
        throw new Exception("Reversión debió proteger la auditoría de costos");
    } catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 51002) {
        Pass(await db.ValoracionesInventario.CountAsync() == 1 && await db.CostosMovimientosInventario.CountAsync() == 8, "Reversión protege apertura e historial de costos");
    }
    Console.WriteLine($"COMPLETADO: {passed} comprobaciones valoración.");
}
finally { await app.StopAsync(); await db.Database.EnsureDeletedAsync(); }

sealed class BanguatPruebaHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var fecha = DateTime.UtcNow.AddHours(-6).ToString("dd/MM/yyyy");
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"<root xmlns=\"http://www.banguat.gob.gt/variables/ws/\"><VarDolar><fecha>{fecha}</fecha><referencia>7.63682</referencia></VarDolar></root>") });
    }
}
