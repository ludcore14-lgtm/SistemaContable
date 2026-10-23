using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
namespace SistemaContable.Api.Services.Fel;

public sealed record ConfiguracionFel(string Proveedor = "", string Ambiente = "Pruebas", string UrlBase = "", int Establecimiento = 1, string NombreComercial = "", string Direccion = "", string Municipio = "", string Departamento = "", string CodigoPostal = "", string? Credencial = null, bool EliminarCredencial = false);
public sealed record ConfiguracionFelGuardada(ConfiguracionFel Datos, string? CredencialProtegida, string Usuario, DateTimeOffset Fecha);

// This contract deliberately has no implementation registered: a provider's documented
// transport, signing, reconciliation and idempotency rules must be implemented first.
public interface ICertificadorFel {
    string Proveedor { get; }
    Task<ResultadoFel> CertificarAsync(SolicitudFel solicitud, CancellationToken ct);
    Task<ResultadoFel> ConsultarAsync(Guid empresaId, string claveOperacion, CancellationToken ct);
    Task<ResultadoFel> AnularAsync(Guid empresaId, string uuid, string motivo, string claveOperacion, CancellationToken ct);
}
public sealed record SolicitudFel(Guid EmpresaId, Guid DocumentoId, string ClaveOperacion, string TipoOperacion, JsonElement Documento);
public sealed record ResultadoFel(string Estado, string? Uuid, string? Serie, string? Numero, string? XmlCertificado, string? Mensaje);

public sealed class ConexionFel(IDataProtectionProvider proteccion, IConfiguration configuration, IWebHostEnvironment environment) {
    readonly string directorio = configuration["Fel:DirectorioConfiguracion"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "fel");
    static readonly SemaphoreSlim Gate = new(1, 1);
    string Ruta(Guid empresa) => Path.Combine(directorio, empresa.ToString("N") + ".json");
    IDataProtector Protector(Guid empresa) => proteccion.CreateProtector("SistemaContable.Fel.Credencial.v1", empresa.ToString("N"));
    public async Task<ConfiguracionFelGuardada?> LeerAsync(Guid empresa, CancellationToken ct) {
        await Gate.WaitAsync(ct);
        try { return File.Exists(Ruta(empresa)) ? JsonSerializer.Deserialize<ConfiguracionFelGuardada>(await File.ReadAllTextAsync(Ruta(empresa), ct)) : null; }
        finally { Gate.Release(); }
    }
    public async Task<ConfiguracionFelGuardada> GuardarAsync(Guid empresa, ConfiguracionFel p, string usuario, CancellationToken ct) {
        if(p.Proveedor==null||p.UrlBase==null||p.NombreComercial==null||p.Direccion==null||p.Municipio==null||p.Departamento==null||p.CodigoPostal==null) throw new ArgumentException("Revisa los campos de configuración FEL.");
        if(p.Ambiente is not ("Pruebas" or "Produccion") || p.Establecimiento < 1 || p.Establecimiento > 999999 || p.Proveedor.Length > 100 || p.UrlBase.Length > 1000 || p.NombreComercial.Length > 200 || p.Direccion.Length > 500 || p.Municipio.Length > 100 || p.Departamento.Length > 100 || p.CodigoPostal.Length > 20 || p.Credencial?.Length > 10000) throw new ArgumentException("Revisa los datos de configuración FEL.");
        if(!string.IsNullOrWhiteSpace(p.UrlBase) && (!Uri.TryCreate(p.UrlBase,UriKind.Absolute,out var uri) || uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))) throw new ArgumentException("La dirección del proveedor debe ser HTTPS, sin credenciales ni parámetros.");
        await Gate.WaitAsync(ct);
        try {
            var ruta=Ruta(empresa); var anterior=File.Exists(ruta)?JsonSerializer.Deserialize<ConfiguracionFelGuardada>(await File.ReadAllTextAsync(ruta,ct)):null;
            var cambioDestino=anterior!=null && (anterior.Datos.Proveedor!=p.Proveedor.Trim() || anterior.Datos.Ambiente!=p.Ambiente || anterior.Datos.UrlBase!=p.UrlBase.Trim());
            var secreto=p.EliminarCredencial?null:!string.IsNullOrWhiteSpace(p.Credencial)?Protector(empresa).Protect(p.Credencial):cambioDestino?null:anterior?.CredencialProtegida;
            var guardada=new ConfiguracionFelGuardada(p with {Proveedor=p.Proveedor.Trim(),UrlBase=p.UrlBase.Trim(),Credencial=null,EliminarCredencial=false},secreto,usuario,DateTimeOffset.UtcNow);
            Directory.CreateDirectory(directorio);var temporal=ruta+"."+Guid.NewGuid().ToString("N")+".tmp";
            try { await File.WriteAllTextAsync(temporal,JsonSerializer.Serialize(guardada),ct);File.Move(temporal,ruta,true); } finally {if(File.Exists(temporal))File.Delete(temporal);}
            return guardada;
        } finally { Gate.Release(); }
    }
    public object Vista(ConfiguracionFelGuardada? c) => new { configuracion=c?.Datos??new ConfiguracionFel(), credencialConfigurada=c?.CredencialProtegida!=null, conexionActiva=false, estado="Pendiente de conector", usuario=c?.Usuario, fecha=c?.Fecha };
}
