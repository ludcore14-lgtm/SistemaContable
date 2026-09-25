using System.Globalization;
using System.Xml;
using System.Xml.Linq;
namespace SistemaContable.Api.Services.Inventario;

public sealed class TipoCambioBanguatService(HttpClient client)
{
    public async Task<object> ConsultarAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.banguat.gob.gt/variables/ws/TipoCambio.asmx");
        request.Headers.Add("SOAPAction", "http://www.banguat.gob.gt/variables/ws/TipoCambioDia");
        request.Content = new StringContent("<soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body><TipoCambioDia xmlns=\"http://www.banguat.gob.gt/variables/ws/\" /></soap:Body></soap:Envelope>", System.Text.Encoding.UTF8, "text/xml");
        using var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var xml = await response.Content.ReadAsStringAsync(ct);
        return Interpretar(xml, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6)));
    }
    public static object Interpretar(string xml, DateOnly hoy)
    {
        using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 });
        var doc = XDocument.Load(reader);
        XNamespace ns = "http://www.banguat.gob.gt/variables/ws/";
        var filas = doc.Descendants(ns + "VarDolar").ToList();
        if (filas.Count != 1) throw new InvalidOperationException("El Banco de Guatemala no devolvió una tasa única del día.");
        var fila = filas[0];
        if (!DateOnly.TryParseExact((string?)fila.Element(ns + "fecha"), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) || fecha != hoy)
            throw new InvalidOperationException("La tasa recibida no corresponde al día de hoy. Ingresa la tasa documentada o reintenta más tarde.");
        if (!decimal.TryParse((string?)fila.Element(ns + "referencia"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var tasa) || tasa <= 0 || tasa > 9999.999999m || decimal.Round(tasa, 6) != tasa)
            throw new InvalidOperationException("El Banco de Guatemala devolvió una tasa inválida.");
        return new { fecha = fecha.ToString("yyyy-MM-dd"), tipoCambio = tasa, fuente = "Banco de Guatemala", moneda = "USD", monedaBase = "GTQ" };
    }
}
