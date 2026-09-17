using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Middleware;
using SistemaContable.Api.Models.Entities;

// Base exclusiva y efímera: nunca usa la conexión del proyecto ni datos existentes.
var database = "SistemaContable_ReglasTests_" + Guid.NewGuid().ToString("N");
var connection = $"Server=(localdb)\\MSSQLLocalDB;Database={database};Integrated Security=true;TrustServerCertificate=true";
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
    await db.Database.MigrateAsync();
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
    Console.WriteLine($"RESULTADO: {passed} comprobaciones correctas.");
}
finally
{
    await app.StopAsync();
    await db.Database.EnsureDeletedAsync();
}
