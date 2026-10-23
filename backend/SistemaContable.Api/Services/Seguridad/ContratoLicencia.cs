using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SistemaContable.Api.Services.Seguridad;

public sealed record ContratoLicencia(int Version, Guid Id, Guid EmpresaId, long Revision, string Modalidad,
    DateOnly Desde, DateOnly Hasta, int UsuariosActivos, string[] Modulos);
public sealed record LicenciaFirmada(string Contenido, string Firma);

public static class PoliticaLicencia
{
    public static readonly string[] Modulos = ["contabilidad", "inventarios", "compras", "ventas", "produccion", "rh", "consultas", "educacion"];
    public static readonly int[] Cupos = [10, 15, 25, 50, 150];
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static DateOnly Hoy => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-6)).DateTime);

    public static void Validar(ContratoLicencia c)
    {
        if (c.Version != 1 || c.Id == Guid.Empty || c.EmpresaId == Guid.Empty || c.Revision < 1 ||
            c.Modalidad is not ("mensual" or "anual") || c.Desde > c.Hasta || c.Hasta.Year > 9998 ||
            !Cupos.Contains(c.UsuariosActivos) || c.Modulos == null || c.Modulos.Length == 0 ||
            c.Modulos.Distinct().Count() != c.Modulos.Length || c.Modulos.Any(m => !Modulos.Contains(m)))
            throw new ArgumentException("La licencia contiene condiciones inválidas.");
    }
    public static ContratoLicencia Verificar(LicenciaFirmada documento, string? clavePublica)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(clavePublica)) throw new ArgumentException("La clave pública del emisor todavía no está configurada.");
            if (documento.Contenido.Length > 16000 || documento.Firma.Length > 2000) throw new ArgumentException("Archivo de licencia demasiado grande.");
            var bytes = Convert.FromBase64String(documento.Contenido);
            using var rsa = RSA.Create(); rsa.ImportFromPem(clavePublica);
            if (rsa.KeySize < 3072 || !rsa.VerifyData(bytes, Convert.FromBase64String(documento.Firma), HashAlgorithmName.SHA256, RSASignaturePadding.Pss))
                throw new ArgumentException("La firma de la licencia no es válida.");
            var contrato = JsonSerializer.Deserialize<ContratoLicencia>(bytes, Json) ?? throw new ArgumentException("Licencia vacía.");
            Validar(contrato); return contrato;
        }
        catch (Exception e) when (e is CryptographicException or FormatException or JsonException or NullReferenceException)
        { throw new ArgumentException("El archivo o la firma de la licencia no son válidos."); }
    }
    public static LicenciaFirmada Firmar(ContratoLicencia contrato, RSA clavePrivada)
    {
        Validar(contrato);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(contrato, Json);
        return new(Convert.ToBase64String(bytes), Convert.ToBase64String(clavePrivada.SignData(bytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)));
    }
    public static string Estado(ContratoLicencia c, DateOnly hoy) => hoy < c.Desde ? "pendiente" : hoy <= c.Hasta ? "vigente" : hoy == c.Hasta.AddDays(1) ? "gracia" : "solo_consulta";
    public static string? Aviso(ContratoLicencia c, DateOnly hoy)
    {
        var dias = c.Hasta.DayNumber - hoy.DayNumber;
        if (hoy < c.Desde) return "La licencia todavía no ha iniciado.";
        if (dias < -1) return "Licencia vencida. Solo consulta disponible; solicita la renovación.";
        if (dias == -1) return "Hoy es el día de gracia. Renueva para continuar registrando operaciones.";
        return dias <= 7 ? $"Tu licencia vence en {dias} días. Solicita la renovación." : dias <= 15 ? $"Aviso de renovación: tu licencia vence en {dias} días." : null;
    }
    public static string? ModuloPermiso(string codigo) => codigo.Split('.')[0] switch
    { "contabilidad" => "contabilidad", "inventario" => "inventarios", "compras" => "compras", "ventas" or "fel" => "ventas", "produccion" => "produccion", "rh" => "rh", "consultas" => "consultas", "educacion" => "educacion", _ => null };
    public static bool Permite(ContratoLicencia c, string? modulo) => modulo == null || c.Modulos.Contains(modulo);
}
