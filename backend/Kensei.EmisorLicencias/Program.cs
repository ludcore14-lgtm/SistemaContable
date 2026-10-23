using System.Security.Cryptography;
using System.Text.Json;
using SistemaContable.Api.Services.Seguridad;

// This owner tool is distributed separately. No private key is copied into the API or frontend.
if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("El emisor requiere protección de la cuenta de Windows.");
if (args.Length < 3) { Console.WriteLine("inicializar <clave.dpapi> <publica.pem> | emitir <clave.dpapi> <contrato.json> <licencia.json>"); return 1; }
var privada = Path.GetFullPath(args[1]);
if (args[0] == "inicializar" && args.Length == 3)
{
    if (File.Exists(privada) || File.Exists(args[2])) throw new InvalidOperationException("Los archivos del emisor ya existen. No se reemplazan claves.");
    using var rsa = RSA.Create(3072);
    Directory.CreateDirectory(Path.GetDirectoryName(privada)!);
    var bytes = rsa.ExportPkcs8PrivateKey();
    try { File.WriteAllBytes(privada, ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser)); }
    finally { CryptographicOperations.ZeroMemory(bytes); }
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[2]))!);
    File.WriteAllText(args[2], rsa.ExportSubjectPublicKeyInfoPem());
    Console.WriteLine("Emisor creado. Clave privada cifrada para esta cuenta de Windows; solo se distribuye la clave pública."); return 0;
}
if (args[0] == "emitir" && args.Length == 4)
{
    if (File.Exists(args[3])) throw new InvalidOperationException("El archivo de salida ya existe.");
    var contrato = JsonSerializer.Deserialize<ContratoLicencia>(File.ReadAllText(args[2]), PoliticaLicencia.Json) ?? throw new ArgumentException("Contrato vacío.");
    PoliticaLicencia.Validar(contrato);
    var bytes = ProtectedData.Unprotect(File.ReadAllBytes(privada), null, DataProtectionScope.CurrentUser);
    using var rsa = RSA.Create();
    try { rsa.ImportPkcs8PrivateKey(bytes, out _); } finally { CryptographicOperations.ZeroMemory(bytes); }
    var sobre = PoliticaLicencia.Firmar(contrato, rsa);
    File.WriteAllText(args[3], JsonSerializer.Serialize(sobre, new JsonSerializerOptions(PoliticaLicencia.Json) { WriteIndented = true }));
    Console.WriteLine("Licencia firmada. Revisa empresa, módulos, cupo y vigencia antes de entregarla."); return 0;
}
throw new ArgumentException("Comando inválido.");
