using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Middleware;
using SistemaContable.Api.Models.Entities;

// Base exclusiva y efímera: nunca usa la conexión del proyecto ni datos existentes.
var database = "SistemaContable_ReglasTests_" + Guid.NewGuid().ToString("N");
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
{
    DataSource = Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB",
    InitialCatalog = database, IntegratedSecurity = true, TrustServerCertificate = true,
    ConnectTimeout = 10
}.ConnectionString;
var builder = WebApplication.CreateBuilder(args);
builder.Environment.EnvironmentName = "Development";
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddApplicationServices();
builder.Services.AddControllers().AddApplicationPart(typeof(AsientosContablesController).Assembly);
await using var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.MapControllers();
var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options;
await using var db = new ApplicationDbContext(options);
var passed = 0;
try
{
    var migrator = db.GetService<IMigrator>();
    await migrator.MigrateAsync("20260918062126_AddSecurity");
    var legacyEmpresa = Guid.NewGuid(); var legacyUnidad = Guid.NewGuid();
    var legacyBodega = Guid.NewGuid(); var legacyArticulo = Guid.NewGuid();
    var legacyFecha = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Empresas (Id, Nombre, Activa, CreatedAtUtc) VALUES ({legacyEmpresa}, N'Legado', 1, {legacyFecha})");
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO CatalogosInventario (Id, EmpresaId, Tipo, Codigo, Nombre, Activo, CreatedAtUtc, UpdatedAtUtc) VALUES ({legacyUnidad}, {legacyEmpresa}, 'unidades', 'UND', N'Unidad histórica', 1, {legacyFecha}, {legacyFecha}), ({legacyBodega}, {legacyEmpresa}, 'bodegas', 'B', N'Bodega histórica', 0, {legacyFecha}, {legacyFecha})");
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO CatalogosInventario (Id, EmpresaId, Tipo, Codigo, Nombre, Activo, UnidadMedidaId, CreatedAtUtc) VALUES ({legacyArticulo}, {legacyEmpresa}, 'productos', 'P', N'Artículo histórico', 1, {legacyUnidad}, {legacyFecha})");
    await migrator.MigrateAsync();
    var migrated = await db.Articulos.AsNoTracking().SingleAsync(x => x.Id == legacyArticulo);
    if (migrated.UnidadMedidaId != legacyUnidad || migrated.CreatedAtUtc != legacyFecha || migrated.Nombre != "Artículo histórico" || migrated.BodegaPredeterminadaId != null || migrated.TipoProducto != null)
        throw new Exception("La migración alteró el artículo histórico.");
    if ((await db.Bodegas.AsNoTracking().SingleAsync(x => x.Id == legacyBodega)).Activo || (await db.UnidadesMedida.AsNoTracking().SingleAsync(x => x.Id == legacyUnidad)).UpdatedAtUtc != legacyFecha)
        throw new Exception("La migración alteró estado/auditoría de maestros.");
    if (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name='CatalogosInventario'").SingleAsync() != 0)
        throw new Exception("Permanece la tabla unificada.");
    Console.WriteLine($"PASS {++passed}: Migración conserva IDs, relaciones, auditoría y estado; elimina tabla unificada");
    await migrator.MigrateAsync("20260918062126_AddSecurity");
    if (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM CatalogosInventario").SingleAsync() != 3)
        throw new Exception("La reversión perdió datos.");
    await migrator.MigrateAsync();
    Console.WriteLine($"PASS {++passed}: Reversión y reaplicación conservan datos anteriores");
    var empresa = new Empresa { Nombre = "Pruebas aisladas" };
    var cuenta = new CuentaContable { EmpresaId = empresa.Id, Codigo = "1", Nombre = "Caja" };
    db.AddRange(empresa, cuenta);
    await db.SaveChangesAsync();
    await app.StartAsync();
    using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    var root = $"/api/empresas/{empresa.Id}";
    var periodos = root + "/periodos-contables";
    var asientos = root + "/asientos-contables";

    async Task<JsonObject?> Request(string method, string path, object? body, int status, string name)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if ((int)response.StatusCode != status)
            throw new Exception($"{name}: esperado {status}, recibido {(int)response.StatusCode}: {text}");
        Console.WriteLine($"PASS {++passed}: {name} ({status})");
        return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text) as JsonObject;
    }
    void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine($"PASS {++passed}: {name}");
    }
    var periodo = (await Request("POST", periodos, new { anio = 2026, mes = 11 }, 201, "Crear período"))!;
    var pid = periodo["id"]!.GetValue<string>();
    var pp = periodos + "/" + pid;
    JsonObject Payload(int numero, decimal importe = 1.23m) => new()
    {
        ["periodoContableId"] = pid, ["fecha"] = "2026-11-10", ["numero"] = numero,
        ["concepto"] = "Prueba", ["createdBy"] = "creador",
        ["detalles"] = new JsonArray(
            new JsonObject { ["cuentaContableId"] = cuenta.Id.ToString(), ["debe"] = importe, ["haber"] = 0 },
            new JsonObject { ["cuentaContableId"] = cuenta.Id.ToString(), ["debe"] = 0, ["haber"] = importe })
    };
    var original = (await Request("POST", asientos, Payload(1), 201, "Crear asiento"))!;
    var ap = asientos + "/" + original["id"]!.GetValue<string>();
    await Request("PUT", pp, new { anio = 2026, mes = 10 }, 409, "Bloquear mes con asientos");
    await Request("PUT", pp, new { anio = 2027, mes = 11 }, 409, "Bloquear año con asientos");
    var unchanged = (await Request("PUT", pp, new { anio = 2026, mes = 11, cerrado = true, fechaInicio = "2026-01-01" }, 200, "PUT idéntico ignora estado/fechas externos"))!;
    Check(unchanged["fechaInicio"]!.GetValue<string>() == "2026-11-01" && !unchanged["cerrado"]!.GetValue<bool>(), "Calendario y estado preservados");
    var update = Payload(1); update["createdBy"] = "intruso";
    var updated = (await Request("PUT", ap, update, 200, "PUT con otro creador"))!;
    Check(updated["createdBy"]!.GetValue<string>() == "creador" && JsonNode.DeepEquals(original["createdAtUtc"], updated["createdAtUtc"]), "Auditoría original preservada");
    update.Remove("createdBy");
    updated = (await Request("PUT", ap, update, 200, "PUT omitiendo creador"))!;
    Check(updated["createdBy"]!.GetValue<string>() == "creador", "Omisión no borra creador");
    foreach (var amount in new[] { 0.001m, 1.234m, 10000000000000000m, decimal.MaxValue, -1m })
    {
        await Request("POST", asientos, Payload(2, amount), 400, $"POST rechaza {amount}");
        await Request("PUT", ap, Payload(1, amount), 400, $"PUT rechaza {amount}");
    }
    await Request("POST", asientos, Payload(2, 9999999999999999.99m), 201, "Acepta máximo decimal(18,2)");
    await Request("POST", asientos, Payload(3, 1.2300m), 201, "Acepta ceros decimales adicionales sin pérdida");
    await Request("POST", asientos, Payload(4, 0.01m), 201, "Acepta un centavo");
    var malformed = Payload(5); malformed["detalles"] = new JsonArray((JsonNode?)null, (JsonNode?)null);
    await Request("POST", asientos, malformed, 400, "Líneas nulas");
    malformed["detalles"] = null;
    await Request("POST", asientos, malformed, 400, "Colección nula");
    foreach (var field in new[] { ("concepto", 501), ("tipoDocumento", 51), ("documentoReferencia", 101), ("createdBy", 101) })
    {
        malformed = Payload(5); malformed[field.Item1] = new string('x', field.Item2);
        await Request("POST", asientos, malformed, 400, "Longitud " + field.Item1);
    }
    malformed = Payload(5); malformed["detalles"]![0]!["descripcion"] = new string('x', 301);
    await Request("POST", asientos, malformed, 400, "Longitud descripción");
    malformed = Payload(5); malformed["detalles"]![1]!["haber"] = 2;
    await Request("POST", asientos, malformed, 409, "Descuadrado");
    await Request("PATCH", pp + "/cerrar", null, 204, "Cerrar con asientos");
    await Request("PUT", pp, new { anio = 2026, mes = 11 }, 409, "PUT de período cerrado");
    await Request("PUT", ap, Payload(1), 409, "PUT de asiento en período cerrado");
    await Request("POST", asientos, Payload(5), 409, "POST en período cerrado");
    var anulacion = new { motivoAnulacion = "Corrección", anuladoPor = "operador" };
    await Request("PATCH", ap + "/anular", anulacion, 409, "Anular en período cerrado");
    await Request("PATCH", pp + "/reabrir", null, 204, "Reabrir con asientos");
    await Request("PATCH", ap + "/anular", new { motivoAnulacion = " ", anuladoPor = "operador" }, 400, "Motivo vacío");
    await Request("PATCH", ap + "/anular", new { motivoAnulacion = "Motivo", anuladoPor = " " }, 400, "Usuario vacío");
    var before = (await Request("GET", ap, null, 200, "Leer antes de anular"))!;
    var annulled = (await Request("PATCH", ap + "/anular", anulacion, 200, "Anulación válida"))!;
    Check(JsonNode.DeepEquals(before["detalles"], annulled["detalles"]) && JsonNode.DeepEquals(before["createdBy"], annulled["createdBy"]) && JsonNode.DeepEquals(before["createdAtUtc"], annulled["createdAtUtc"]) && annulled["anulado"]!.GetValue<bool>() && annulled["fechaAnulacionUtc"] is not null && annulled["anuladoPor"]!.GetValue<string>() == "operador" && annulled["motivoAnulacion"]!.GetValue<string>() == "Corrección", "Anulación conserva detalles y auditoría");
    await Request("PATCH", ap + "/anular", anulacion, 409, "Doble anulación");
    await Request("PUT", ap, Payload(1), 409, "PUT de asiento anulado");
    await Request("PATCH", asientos + "/" + Guid.NewGuid() + "/anular", anulacion, 404, "Anulación inexistente");
    // Período con un único asiento anulado también queda protegido.
    var solo = (await Request("POST", periodos, new { anio = 2026, mes = 12 }, 201, "Período adicional"))!;
    var soloId = solo["id"]!.GetValue<string>();
    var soloBody = Payload(5); soloBody["periodoContableId"] = soloId; soloBody["fecha"] = "2026-12-01";
    var soloAsiento = (await Request("POST", asientos, soloBody, 201, "Asiento único"))!;
    await Request("PATCH", asientos + "/" + soloAsiento["id"]!.GetValue<string>() + "/anular", anulacion, 200, "Anular único asiento");
    await Request("PUT", periodos + "/" + soloId, new { anio = 2027, mes = 1 }, 409, "Período con solo anulados");
    var empty = (await Request("POST", periodos, new { anio = 2028, mes = 1 }, 201, "Período vacío"))!;
    var ep = periodos + "/" + empty["id"]!.GetValue<string>();
    var leap = (await Request("PUT", ep, new { anio = 2028, mes = 2 }, 200, "Cambiar período vacío"))!;
    Check(leap["fechaFin"]!.GetValue<string>() == "2028-02-29", "Fechas de mes bisiesto");
    await Request("PUT", ep, new { anio = 2026, mes = 11 }, 409, "Período duplicado");
    await Request("PUT", ep, new { anio = 1999, mes = 1 }, 400, "Año inválido");
    await Request("PUT", ep, new { anio = 2026, mes = 13 }, 400, "Mes inválido");
    // Catálogos de inventarios: persistencia, reglas y aislamiento por empresa.
    var inv = root + "/inventario/";
    var unidad = (await Request("POST", inv + "unidades", new { codigo = "und", nombre = " Unidad " }, 201, "Crear unidad"))!;
    var uid = unidad["id"]!.GetValue<string>();
    Check(unidad["codigo"]!.GetValue<string>() == "UND" && unidad["nombre"]!.GetValue<string>() == "Unidad", "Normaliza código y nombre");
    await Request("POST", inv + "unidades", new { codigo = "UND", nombre = "Duplicada" }, 409, "Código duplicado");
    var bodega = (await Request("POST", inv + "bodegas", new { codigo = "CENTRAL", nombre = "Bodega central" }, 201, "Crear bodega"))!;
    var bid = bodega["id"]!.GetValue<string>();
    var unidad2 = (await Request("POST", inv + "unidades", new { codigo = "KG", nombre = "Kilogramo" }, 201, "Crear otra unidad"))!;
    var u2id = unidad2["id"]!.GetValue<string>();
    var producto = (await Request("POST", inv + "productos", new { codigo = "P-001", nombre = "Tornillo", unidadMedidaId = uid, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 201, "Crear producto"))!;
    var prid = producto["id"]!.GetValue<string>();
    await Request("PATCH", inv + "unidades/" + uid + "/desactivar", null, 409, "Unidad asignada protegida");
    await Request("PUT", inv + "productos/" + prid, new { codigo = "P-001", nombre = "Tornillo cambiado", unidadMedidaId = u2id, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 409, "Unidad base inmutable");
    var productoEditado = (await Request("PUT", inv + "productos/" + prid, new { codigo = "P-001", nombre = "Tornillo galvanizado", unidadMedidaId = uid, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 200, "Editar producto"))!;
    Check(JsonNode.DeepEquals(producto["createdAtUtc"], productoEditado["createdAtUtc"]) && productoEditado["updatedAtUtc"] is not null, "Auditoría de catálogo");
    await Request("POST", inv + "productos", new { codigo = "P-002", nombre = "Sin unidad" }, 400, "Producto exige unidad");
    await Request("POST", inv + "productos", new { codigo = "P-002", nombre = "Sin unidad", unidadMedidaId = Guid.Empty }, 400, "Unidad vacía");
    await Request("POST", inv + "bodegas", new { codigo = "B-002", nombre = "Bodega", unidadMedidaId = uid }, 400, "Bodega no admite unidad");
    await Request("POST", inv + "unidades", new { codigo = "A B", nombre = "Unidad" }, 400, "Código con espacios");
    await Request("POST", inv + "unidades", new { codigo = "M", nombre = " " }, 400, "Nombre blanco");
    await Request("POST", inv + "unidades", new { codigo = new string('X', 31), nombre = "Unidad" }, 400, "Código excesivo");
    await Request("PATCH", inv + "unidades/" + u2id + "/desactivar", null, 200, "Desactivar unidad libre");
    await Request("POST", inv + "productos", new { codigo = "P-002", nombre = "Inactivo", unidadMedidaId = u2id, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 409, "Rechaza unidad inactiva");
    await Request("PATCH", inv + "unidades/" + u2id + "/activar", null, 200, "Reactivar unidad");
    await Request("PATCH", inv + "productos/" + prid + "/desactivar", null, 200, "Desactivar producto");
    await Request("POST", inv + "productos", new { codigo = "p-001", nombre = "Duplicado inactivo", unidadMedidaId = uid, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 409, "Inactivo conserva código");
    var lista = await client.GetFromJsonAsync<JsonArray>(inv + "productos");
    Check(lista!.Count == 1 && !lista[0]!["activo"]!.GetValue<bool>(), "Listado conserva producto inactivo");
    await Request("PATCH", inv + "productos/" + prid + "/activar", null, 200, "Reactivar producto");
    var otra = new Empresa { Nombre = "Segunda empresa pruebas" };
    db.Empresas.Add(otra); await db.SaveChangesAsync();
    var invOtra = $"/api/empresas/{otra.Id}/inventario/";
    await Request("POST", invOtra + "productos", new { codigo = "P-001", nombre = "Cruce", unidadMedidaId = uid, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 409, "No usa unidad de otra empresa");
    await Request("PUT", invOtra + "productos/" + prid, new { codigo = "P-001", nombre = "Cruce", unidadMedidaId = uid, bodegaPredeterminadaId = bid, tipoProducto = "Venta" }, 404, "No edita producto de otra empresa");
    await Request("PATCH", invOtra + "productos/" + prid + "/desactivar", null, 404, "No desactiva producto ajeno");
    var otraLista = await client.GetFromJsonAsync<JsonArray>(invOtra + "productos");
    Check(otraLista!.Count == 0, "No lista productos ajenos");
    await Request("POST", invOtra + "unidades", new { codigo = "UND", nombre = "Unidad" }, 201, "Mismo código permitido en otra empresa");
    var bodega2 = (await Request("POST", inv + "bodegas", new { codigo = "SEC", nombre = "Secundaria" }, 201, "Crear segunda bodega"))!;
    var b2id = bodega2["id"]!.GetValue<string>();
    await Request("POST", inv + "productos", new { codigo = "SIN-B", nombre = "Sin bodega", unidadMedidaId = uid, tipoProducto = "Venta" }, 400, "Exige bodega");
    await Request("POST", inv + "productos", new { codigo = "SIN-T", nombre = "Sin tipo", unidadMedidaId = uid, bodegaPredeterminadaId = bid }, 400, "Exige clasificación");
    await Request("POST", inv + "productos", new { codigo = "MAL-T", nombre = "Tipo inválido", unidadMedidaId = uid, bodegaPredeterminadaId = bid, tipoProducto = "Otro" }, 400, "Rechaza clasificación desconocida");
    await Request("PATCH", inv + "bodegas/" + bid + "/desactivar", null, 409, "Protege bodega predeterminada");
    await Request("PATCH", inv + "bodegas/" + b2id + "/desactivar", null, 200, "Desactiva bodega libre");
    await Request("POST", inv + "productos", new { codigo = "B-INACTIVA", nombre = "Inválido", unidadMedidaId = uid, bodegaPredeterminadaId = b2id, tipoProducto = "Venta" }, 409, "Rechaza bodega inactiva");
    await Request("PATCH", inv + "bodegas/" + b2id + "/activar", null, 200, "Reactiva bodega libre");
    var bAjena = (await Request("POST", invOtra + "bodegas", new { codigo = "CENTRAL", nombre = "Bodega ajena" }, 201, "Crea bodega en otra empresa"))!;
    await Request("POST", inv + "productos", new { codigo = "B-AJENA", nombre = "Inválido", unidadMedidaId = uid, bodegaPredeterminadaId = bAjena["id"]!.GetValue<string>(), tipoProducto = "Venta" }, 409, "Rechaza bodega ajena");
    await Request("POST", inv + "productos", new { codigo = "NO-BODEGA", nombre = "Inválido", unidadMedidaId = uid, bodegaPredeterminadaId = uid, tipoProducto = "Venta" }, 409, "Una unidad no puede ser bodega");
    foreach (var clasificacion in new[] { "ActivoFijo", "Produccion", "Venta" })
        await Request("PUT", inv + "productos/" + prid, new { codigo = "P-001", nombre = "Tornillo", unidadMedidaId = uid, bodegaPredeterminadaId = b2id, tipoProducto = clasificacion }, 200, "Clasificación editable: " + clasificacion);
    Check(await db.ArticulosBodegas.CountAsync(x => x.ArticuloId == Guid.Parse(prid)) == 2, "Cambio de bodega conserva ambas asignaciones sin duplicar artículo");
    Check(await db.Articulos.CountAsync(x => x.EmpresaId == empresa.Id) == 1 && await db.Bodegas.CountAsync(x => x.EmpresaId == empresa.Id) == 2 && await db.UnidadesMedida.CountAsync(x => x.EmpresaId == empresa.Id) == 2, "Datos en tablas independientes; errores no insertan registros");
    try
    {
        await migrator.MigrateAsync("20260918062126_AddSecurity");
        throw new Exception("Reversión debió bloquear la pérdida de asignaciones.");
    }
    catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 51001)
    { Console.WriteLine($"PASS {++passed}: Bloquea reversión destructiva de asignaciones/clasificación"); }
    Check(await db.ArticulosBodegas.CountAsync(x => x.ArticuloId == Guid.Parse(prid)) == 2, "Reversión rechazada conserva asignaciones");
    // La reversión puede haber retirado migraciones posteriores antes del bloqueo.
    // Restaura el esquema actual antes de continuar las consultas de esta base de pruebas.
    await migrator.MigrateAsync();
    otra.Activa = false; await db.SaveChangesAsync();
    await Request("POST", invOtra + "bodegas", new { codigo = "B", nombre = "Bodega" }, 409, "Empresa inactiva solo consulta");
    var inactivaLista = await client.GetAsync(invOtra + "unidades");
    Check(inactivaLista.IsSuccessStatusCode, "Consulta de empresa inactiva");
    await Request("GET", inv + "desconocido", null, 404, "Catálogo inexistente");
    await Request("GET", $"/api/empresas/{Guid.NewGuid()}/inventario/productos", null, 404, "Empresa inexistente");

    Console.WriteLine($"RESULTADO: {passed} comprobaciones correctas.");
}
finally
{
    await app.StopAsync();
    await db.Database.EnsureDeletedAsync();
}
