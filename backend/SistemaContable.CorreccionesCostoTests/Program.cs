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

var database = "SistemaContable_CorreccionesTests_" + Guid.NewGuid().ToString("N");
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
    Task<decimal> Saldo(Guid bodega) => db.ExistenciasInventario.Where(x => x.EmpresaId == empresa.Id && x.ArticuloId == articulo.Id && x.BodegaId == bodega).Select(x => x.Cantidad).SingleOrDefaultAsync();


    var valoracion = $"/api/empresas/{empresa.Id}/inventario-valoracion";
    var url = valoracion + "/correcciones";
    object Costo(decimal n, string moneda = "GTQ", decimal tc = 1m) => new { costoUnitario = n, moneda, tipoCambio = tc };
    async Task<Guid> Entrada(decimal n, decimal costo, Guid? producto = null) {
        var respuesta = await client.PostAsJsonAsync(root, new { solicitudId = Guid.NewGuid(), articuloId = producto ?? articulo.Id, tipo = "Entrada", cantidad = n, bodegaDestinoId = central.Id, motivo = "Prueba", costo = producto == null ? Costo(costo) : null });
        respuesta.EnsureSuccessStatusCode(); return (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
    }
    JsonObject Solicitud(Guid movimiento, decimal costo, JsonObject? previa = null, Guid? id = null, string moneda = "GTQ", decimal tc = 1m) => System.Text.Json.JsonSerializer.SerializeToNode(new {
        solicitudId = id ?? Guid.NewGuid(), movimientoId = movimiento, costo = Costo(costo,moneda,tc), motivo = "Corrección documentada", referencia = "TEST",
        cantidadEsperada = previa?["cantidadValorada"]?.GetValue<decimal>(), valorEsperado = previa?["valorAnterior"]?.GetValue<decimal>(), correccionAnteriorId = previa?["correccionAnteriorId"]?.GetValue<Guid>()
    })!.AsObject();
    async Task<JsonObject> Previa(Guid m, decimal costo, string moneda = "GTQ", decimal tc = 1m) {
        var respuesta = await client.PostAsJsonAsync(url + "/vista-previa", Solicitud(m,costo,moneda:moneda,tc:tc));
        respuesta.EnsureSuccessStatusCode(); return (await respuesta.Content.ReadFromJsonAsync<JsonObject>())!;
    }
    async Task<decimal> Valor() => await db.ValoracionesInventario.AsNoTracking().Where(x => x.ArticuloId == articulo.Id).Select(x => x.ValorTotal).SingleAsync();
    await Status(await client.PostAsJsonAsync(url, Solicitud(Guid.NewGuid(),100)), HttpStatusCode.Unauthorized, "Corrección exige sesión");
    var adminToken = (await Login("admin"))["token"]!.GetValue<string>();
    var regularToken = (await Login("oper"))["token"]!.GetValue<string>();
    client.DefaultRequestHeaders.Authorization = new("Bearer", adminToken);
    await Status(await client.PostAsJsonAsync(valoracion + "/apertura", new { solicitudId = Guid.NewGuid(), articuloId = articulo.Id, cantidadEsperada = 0, costo = Costo(0), motivo = "Apertura" }), HttpStatusCode.OK, "Apertura vacía de prueba");
    var primera = await Entrada(1000,100);
    var segunda = await Entrada(1000,0);
    Pass(await Valor() == 100000m && await Saldo(central.Id) == 2000m, "Reproduce entrada de 1000 a 100 y 1000 a cero");
    client.DefaultRequestHeaders.Authorization = new("Bearer", regularToken);
    await Status(await client.PostAsJsonAsync(url + "/vista-previa", Solicitud(segunda,100)), HttpStatusCode.Forbidden, "Vista previa exige permiso de corregir");
    await Status(await client.PostAsJsonAsync(url, Solicitud(segunda,100)), HttpStatusCode.Forbidden, "Registrar exige permiso de corregir");
    var ver = await db.Permisos.SingleAsync(x => x.Codigo == CatalogoPermisos.InventarioValoracionVer);
    var abrir = await db.Permisos.SingleAsync(x => x.Codigo == CatalogoPermisos.InventarioValoracionCrear);
    db.RolPermisos.AddRange(new RolPermiso { RolId = rol.Id, PermisoId = ver.Id }, new RolPermiso { RolId = rol.Id, PermisoId = abrir.Id }); await db.SaveChangesAsync();
    await Status(await client.PostAsJsonAsync(url, Solicitud(segunda,100)), HttpStatusCode.Forbidden, "Ver y abrir valoración no concede corregir");
    var permiso = await db.Permisos.SingleAsync(x => x.Codigo == CatalogoPermisos.InventarioCostosCorregir);
    var asignacion = new RolPermiso { RolId = rol.Id, PermisoId = permiso.Id }; db.Add(asignacion); await db.SaveChangesAsync();
    await Status(await client.PostAsJsonAsync(url + "/vista-previa", Solicitud(primera,90)), HttpStatusCode.Conflict, "Bloquea entrada con movimientos posteriores");
    await Status(await client.PostAsJsonAsync(url + "/vista-previa", Solicitud(segunda,100.00001m)), HttpStatusCode.BadRequest, "Rechaza quinto decimal");
    await Status(await client.PostAsJsonAsync(url + "/vista-previa", Solicitud(segunda,-1)), HttpStatusCode.BadRequest, "Rechaza costo negativo");
    var sinMotivo = Solicitud(segunda,100); sinMotivo["motivo"] = " ";
    await Status(await client.PostAsJsonAsync(url + "/vista-previa", sinMotivo), HttpStatusCode.BadRequest, "Exige motivo");
    var previa = await Previa(segunda,100);
    Pass(previa["diferencia"]!.GetValue<decimal>() == 100000 && previa["valorNuevo"]!.GetValue<decimal>() == 200000 && previa["promedioNuevo"]!.GetValue<decimal>() == 100, "Vista previa calcula ejemplo solicitado");
    Pass(await Valor() == 100000 && await db.CorreccionesCostosInventario.CountAsync() == 0, "Vista previa no modifica datos");
    await Status(await client.PostAsJsonAsync(url, Solicitud(segunda,100)), HttpStatusCode.Conflict, "Exige snapshot revisado");
    var req = Solicitud(segunda,100,previa);
    var resultado = await client.PostAsJsonAsync(url,req); await Status(resultado,HttpStatusCode.OK,"Rol autorizado registra corrección");
    var guardada = (await resultado.Content.ReadFromJsonAsync<JsonObject>())!;
    Pass(await Valor() == 200000 && await Saldo(central.Id) == 2000 && await db.MovimientosInventario.CountAsync() == 2, "Corrige valor sin movimientos ni cantidades nuevas");
    var original = await db.CostosMovimientosInventario.AsNoTracking().SingleAsync(x => x.MovimientoId == segunda);
    Pass(original.CostoEntrada == 0 && original.ValorMovimiento == 0 && original.ValorFinal == 100000, "Conserva costo y saldo histórico originales");
    var audit = await db.CorreccionesCostosInventario.AsNoTracking().SingleAsync();
    Pass(audit.UsuarioId == normal.Id && audit.Motivo == "Corrección documentada" && audit.CostoAnterior == 0 && audit.CostoNuevo == 100, "Auditoría conserva actor y costos");
    await Status(await client.PostAsJsonAsync(url,req), HttpStatusCode.OK, "Reintento devuelve corrección existente");
    Pass(await db.CorreccionesCostosInventario.CountAsync() == 1 && await Valor() == 200000, "Reintento no duplica valor");
    var distinto = (JsonObject)req.DeepClone(); distinto["costo"]!["costoUnitario"] = 101;
    await Status(await client.PostAsJsonAsync(url,distinto), HttpStatusCode.Conflict, "Solicitud reutilizada con otro costo rechazada");
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,90,previa)), HttpStatusCode.Conflict, "Rechaza confirmación basada en vista previa antigua");
    await Status(await client.PostAsJsonAsync(url + "/vista-previa",Solicitud(segunda,100)), HttpStatusCode.BadRequest, "Rechaza corrección sin diferencia");
    var pError = await Previa(segunda,10000);
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,10000,pError)), HttpStatusCode.OK, "Permite nueva corrección enlazada");
    var pCien = await Previa(segunda,100);
    Pass(pCien["diferencia"]!.GetValue<decimal>() == -9900000, "Corregir 10000 a 100 calcula reducción exacta");
    var simultanea = Solicitud(segunda,100,pCien);
    var respuestas = await Task.WhenAll(client.PostAsJsonAsync(url,simultanea),client.PostAsJsonAsync(url,simultanea));
    Pass(respuestas.All(x => x.StatusCode == HttpStatusCode.OK) && await db.CorreccionesCostosInventario.CountAsync() == 3 && await Valor() == 200000, "Reintentos concurrentes se aplican una sola vez");
    var pUsd = await Previa(segunda,10,"USD",7.63682m);
    Pass(pUsd["costoNuevo"]!.GetValue<decimal>() == 76.3682m, "Corrección USD convierte a cuatro decimales");
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,10,pUsd,moneda:"USD",tc:7.63682m)), HttpStatusCode.OK, "Registra costo original USD y tipo de cambio");
    Pass(await Valor() == 176368.2m, "Mantiene el valor de la primera entrada a distinto costo");
    var pRestore = await Previa(segunda,100);
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,100,pRestore)), HttpStatusCode.OK, "Restablece costo para pruebas siguientes");
    var history = (await client.GetFromJsonAsync<JsonObject>(url + $"?articuloId={articulo.Id}"))!;
    Pass(history["total"]!.GetValue<int>() == 5, "Historial muestra todas las correcciones");
    await Status(await client.GetAsync(url + $"?articuloId={articulo.Id}&pagina=0"),HttpStatusCode.BadRequest,"Historial valida paginación");
    await Status(await client.PostAsJsonAsync(url.Replace(empresa.Id.ToString(),otra.Id.ToString()),req),HttpStatusCode.Forbidden,"Corrección aislada por empresa de sesión");
    await Status(await client.GetAsync(url + $"?articuloId={Guid.NewGuid()}"),HttpStatusCode.BadRequest,"Historial valida artículo");
    db.Remove(asignacion); await db.SaveChangesAsync();
    await Status(await client.PostAsJsonAsync(url + "/vista-previa",Solicitud(segunda,90)),HttpStatusCode.Forbidden,"Revocar permiso aplica inmediatamente");
    client.DefaultRequestHeaders.Authorization = new("Bearer", adminToken);
    var pNoventa = await Previa(segunda,90);
    Pass(pNoventa["valorNuevo"]!.GetValue<decimal>() == 190000,"Super Usuario usa bypass");
    await Entrada(1,0,articulo2.Id);
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,90,pNoventa)),HttpStatusCode.OK,"Movimientos de otro artículo no bloquean");
    var pp = await Previa(segunda,100);
    await db.ExistenciasInventario.Where(x => x.ArticuloId == articulo.Id).ExecuteUpdateAsync(x => x.SetProperty(v => v.Cantidad,1999));
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,100,pp)),HttpStatusCode.Conflict,"Divergencia física bloquea corrección");
    await db.ExistenciasInventario.Where(x => x.ArticuloId == articulo.Id).ExecuteUpdateAsync(x => x.SetProperty(v => v.Cantidad,2000));
    await db.Articulos.Where(x => x.Id == articulo.Id).ExecuteUpdateAsync(x => x.SetProperty(v => v.Activo,false));
    await Status(await client.PostAsJsonAsync(url + "/vista-previa",Solicitud(segunda,100)),HttpStatusCode.Conflict,"Artículo inactivo bloqueado");
    await db.Articulos.Where(x => x.Id == articulo.Id).ExecuteUpdateAsync(x => x.SetProperty(v => v.Activo,true));
    var salida = await client.PostAsJsonAsync(root,new { solicitudId = Guid.NewGuid(), articuloId = articulo.Id, tipo = "Salida", cantidad = 1, bodegaOrigenId = central.Id, motivo = "Prueba" });
    salida.EnsureSuccessStatusCode();
    Pass(await Valor() == 189905m,"Salida posterior usa promedio corregido 95");
    await Status(await client.PostAsJsonAsync(url,Solicitud(segunda,100,pp)),HttpStatusCode.Conflict,"Movimiento posterior entre vista previa y confirmar bloquea");
    var salidaId = (await salida.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
    await Status(await client.PostAsJsonAsync(url + "/vista-previa",Solicitud(salidaId,100)),HttpStatusCode.BadRequest,"No permite corregir una salida");
    var noValorada = await db.MovimientosInventario.Where(x => x.ArticuloId == articulo2.Id).Select(x => x.Id).SingleAsync();
    await Status(await client.PostAsJsonAsync(url + "/vista-previa",Solicitud(noValorada,100)),HttpStatusCode.Conflict,"No corrige entrada sin valoración");
    try { await db.GetService<IMigrator>().MigrateAsync("20260925044719_AddValoracionInventario"); throw new Exception("Debe proteger auditoría"); }
    catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 51003) { Pass(await db.CorreccionesCostosInventario.CountAsync() == 6,"Migración impide eliminar auditoría registrada"); }
    Console.WriteLine($"COMPLETADO: {passed} comprobaciones de correcciones.");
}
finally { await app.StopAsync(); await db.Database.EnsureDeletedAsync(); }
