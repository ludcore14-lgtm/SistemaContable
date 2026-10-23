using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;

public sealed record CarreraEducacionRequest(string Codigo, string Nombre, [property:JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]decimal Mensualidad, bool Activa = true, Guid? Version = null);
public sealed record FilaCatalogoCarreras(string? Codigo, string? Nombre, string? Mensualidad);
public sealed record ImportarCarrerasRequest(FilaCatalogoCarreras[] Filas, bool ActualizarExistentes = false, Guid? SolicitudId = null, string? Huella = null);
public sealed record RevisionFilaCarrera(int Registro, string Codigo, string Nombre, decimal? Mensualidad, Guid? CarreraId, string? NombreAnterior, decimal? MensualidadAnterior, string Accion, string Detalle);
public sealed record RevisionCatalogoCarreras(RevisionFilaCarrera[] Filas, int Nuevas, int Actualizadas, int Omitidas, int Errores, string Huella);

public sealed partial class EducacionController
{
    static string NormalizarCarrera(string? valor) => Regex.Replace(new string((valor ?? "").Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC).Trim(), @"\s+", " ").ToUpperInvariant();
    static string CodigoAutomatico(HashSet<string> ocupados)
    {
        for (int n = 1; n < int.MaxValue; n++) { var codigo = "CAR-" + n.ToString("D6"); if (ocupados.Add(NormalizarCarrera(codigo))) return codigo; }
        throw new InvalidOperationException("Se agotaron los códigos automáticos de carreras.");
    }
    static bool PrecioCatalogo(string? texto, out decimal importe)
    {
        importe = 0; var s = (texto ?? "").Trim();
        // Usar valores decimales exactos y no interpretar separadores de miles ambiguos.
        if (!Regex.IsMatch(s, @"^\d{1,9}([.,]\d{1,2})?$")) return false;
        return decimal.TryParse(s.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out importe) && Dinero(importe) && importe > 0;
    }
    [HttpGet("carreras")]
    public async Task<IActionResult> Carreras(Guid empresaId, CancellationToken ct) => Ok(await db.Set<EduCarrera>().AsNoTracking().Where(x => x.EmpresaId == empresaId).OrderBy(x => x.Nombre).ToListAsync(ct));
    [HttpPost("carreras")]
    public Task<IActionResult> CrearCarrera(Guid empresaId, CarreraEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        ValidarCarrera(p); await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        var actuales = await db.Set<EduCarrera>().Where(x => x.EmpresaId == empresaId).ToListAsync(ct);
        if (actuales.Any(x => NormalizarCarrera(x.Nombre) == NormalizarCarrera(p.Nombre))) throw new ArgumentException("Ya existe esa carrera. Puedes editarla desde el catálogo.");
        if (p.Codigo.Trim() != "" && actuales.Any(x => NormalizarCarrera(x.Codigo) == NormalizarCarrera(p.Codigo))) throw new ArgumentException("Ya existe ese código de carrera.");
        var codigo = p.Codigo.Trim() == "" ? CodigoAutomatico(actuales.Select(x => NormalizarCarrera(x.Codigo)).ToHashSet()) : p.Codigo.Trim();
        var carrera = new EduCarrera { EmpresaId = empresaId, Codigo = codigo, Nombre = p.Nombre.Trim(), Mensualidad = p.Mensualidad, Activa = p.Activa };
        db.Add(carrera); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return carrera;
    });
    [HttpPut("carreras/{id:guid}")]
    public Task<IActionResult> EditarCarrera(Guid empresaId, Guid id, CarreraEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        ValidarCarrera(p); await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        var carrera = await db.Set<EduCarrera>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct) ?? throw new ArgumentException("Carrera inexistente.");
        if (p.Version != carrera.Version) throw new InvalidOperationException("La carrera cambió. Actualiza antes de guardar.");
        var otras = await db.Set<EduCarrera>().AsNoTracking().Where(x => x.EmpresaId == empresaId && x.Id != id).ToListAsync(ct);
        if (otras.Any(x => NormalizarCarrera(x.Nombre) == NormalizarCarrera(p.Nombre))) throw new ArgumentException("Ya existe otra carrera con ese nombre.");
        if (p.Codigo.Trim() != "" && otras.Any(x => NormalizarCarrera(x.Codigo) == NormalizarCarrera(p.Codigo))) throw new ArgumentException("Ya existe ese código de carrera.");
        carrera.Codigo = p.Codigo.Trim() == "" ? carrera.Codigo : p.Codigo.Trim(); carrera.Nombre = p.Nombre.Trim(); carrera.Mensualidad = p.Mensualidad; carrera.Activa = p.Activa; carrera.Version = Guid.NewGuid();
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return carrera;
    });
    static void ValidarCarrera(CarreraEducacionRequest p)
    {
        if (p.Codigo == null || p.Codigo.Length > 30 || string.IsNullOrWhiteSpace(p.Nombre) || p.Nombre.Length > 160 || !Dinero(p.Mensualidad) || p.Mensualidad == 0 || p.Codigo.Any(char.IsControl) || p.Nombre.Any(char.IsControl)) throw new ArgumentException("Indica nombre y mensualidad positiva. El código es opcional (hasta 30 caracteres).");
    }
    async Task<RevisionCatalogoCarreras> PrepararCatalogo(Guid empresa, ImportarCarrerasRequest p, CancellationToken ct)
    {
        if (p.Filas == null || p.Filas.Length == 0 || p.Filas.Length > 500 || p.Filas.Any(f => f == null)) throw new ArgumentException("Selecciona un archivo con entre 1 y 500 carreras.");
        var actuales = await db.Set<EduCarrera>().AsNoTracking().Where(x => x.EmpresaId == empresa).OrderBy(x => x.Id).ToListAsync(ct);
        var nombresDuplicados = p.Filas.GroupBy(f => NormalizarCarrera(f.Nombre)).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var codigosDuplicados = p.Filas.Where(f => !string.IsNullOrWhiteSpace(f.Codigo)).GroupBy(f => NormalizarCarrera(f.Codigo)).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var ocupados = actuales.Select(x => NormalizarCarrera(x.Codigo)).Concat(p.Filas.Where(f => !string.IsNullOrWhiteSpace(f.Codigo)).Select(f => NormalizarCarrera(f.Codigo))).ToHashSet();
        var filas = new List<RevisionFilaCarrera>();
        foreach (var (f, n) in p.Filas.Select((f, n) => (f, n + 1)))
        {
            string codigo = (f.Codigo ?? "").Trim(), nombre = (f.Nombre ?? "").Trim(), accion = "Error", detalle = ""; decimal? precio = null; EduCarrera? actual = null;
            if (nombre == "" || nombre.Length > 160 || nombre.Any(char.IsControl)) detalle = "Nombre obligatorio, hasta 160 caracteres.";
            else if (codigo.Length > 30 || codigo.Any(char.IsControl)) detalle = "Código de hasta 30 caracteres.";
            else if (!PrecioCatalogo(f.Mensualidad, out var parsed)) detalle = "Mensualidad positiva, hasta dos decimales y sin separadores de miles (ejemplo: 875.00).";
            else if (nombresDuplicados.Contains(NormalizarCarrera(nombre)) || codigo != "" && codigosDuplicados.Contains(NormalizarCarrera(codigo))) detalle = "Carrera o código repetido dentro del archivo. Conserva un solo registro.";
            else
            {
                precio = parsed;
                var porNombre = actuales.Where(x => NormalizarCarrera(x.Nombre) == NormalizarCarrera(nombre)).ToList();
                var porCodigo = codigo == "" ? [] : actuales.Where(x => NormalizarCarrera(x.Codigo) == NormalizarCarrera(codigo)).ToList();
                if (porCodigo.Count > 1 || codigo == "" && porNombre.Count > 1) detalle = "Hay varias coincidencias en el catálogo; indica un código único.";
                else
                {
                    actual = porCodigo.SingleOrDefault() ?? (codigo == "" ? porNombre.SingleOrDefault() : null);
                    if (porNombre.Any(x => x.Id != actual?.Id)) detalle = "El nombre ya existe con otro código. Usa el código de esa carrera.";
                    else if (actual == null) { if (codigo == "") codigo = CodigoAutomatico(ocupados); accion = "Crear"; detalle = "Nueva carrera y tarifa mensual."; }
                    else
                    {
                        codigo = actual.Codigo;
                        if (actual.Nombre == nombre && actual.Mensualidad == precio) { accion = "Sin cambios"; detalle = "La carrera y la tarifa ya coinciden."; }
                        else if (!p.ActualizarExistentes) { accion = "Omitir"; detalle = "Ya existe. Activa la actualización de existentes para modificarla."; }
                        else { accion = "Actualizar"; detalle = actual.Activa ? "Actualizar nombre o tarifa; conservar cargos anteriores." : "Actualizar nombre o tarifa; conservar estado inactivo."; }
                    }
                }
            }
            filas.Add(new(n, codigo, nombre, precio, actual?.Id, actual?.Nombre, actual?.Mensualidad, accion, detalle));
        }
        var huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { empresa, p.Filas, p.ActualizarExistentes, catalogo = actuales.Select(x => new { x.Id, x.Codigo, x.Nombre, x.Mensualidad, x.Activa, x.Version }) }))));
        return new(filas.ToArray(), filas.Count(f => f.Accion == "Crear"), filas.Count(f => f.Accion == "Actualizar"), filas.Count(f => f.Accion is "Omitir" or "Sin cambios"), filas.Count(f => f.Accion == "Error"), huella);
    }
    [HttpPost("carreras/revisar-importacion"), RequestSizeLimit(1048576)]
    public Task<IActionResult> RevisarImportacionCarreras(Guid empresaId, ImportarCarrerasRequest p, CancellationToken ct) => Ejecutar(async () => await PrepararCatalogo(empresaId, p, ct));
    [HttpPost("carreras/importar"), RequestSizeLimit(1048576)]
    public Task<IActionResult> ImportarCarreras(Guid empresaId, ImportarCarrerasRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        if (p.SolicitudId == null || p.SolicitudId == Guid.Empty || p.Huella?.Length != 64) throw new ArgumentException("Revisa el archivo antes de confirmar la carga.");
        var huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("catalogo-carreras:" + JsonSerializer.Serialize(p))));
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct); var actor = await Actor(ct);
        var previo = await db.Set<EduLote>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.SolicitudId == p.SolicitudId, ct);
        if (previo != null) { if (previo.Huella != huella || previo.Usuario != actor) throw new InvalidOperationException("Esta solicitud ya se usó con otros datos."); return JsonSerializer.Deserialize<JsonElement>(previo.ResultadoJson); }
        var revision = await PrepararCatalogo(empresaId, p, ct);
        if (revision.Huella != p.Huella) throw new InvalidOperationException("El catálogo cambió después de la revisión. Revisa el archivo nuevamente.");
        if (revision.Errores > 0) throw new ArgumentException("Corrige los registros con error antes de importar. No se guardó ningún registro.");
        if (revision.Nuevas + revision.Actualizadas == 0) throw new InvalidOperationException("No hay carreras nuevas ni modificaciones para guardar.");
        foreach (var fila in revision.Filas.Where(f => f.Accion is "Crear" or "Actualizar"))
        {
            EduCarrera c;
            if (fila.Accion == "Crear") { c = new() { EmpresaId = empresaId, Codigo = fila.Codigo }; db.Add(c); }
            else c = await db.Set<EduCarrera>().SingleAsync(x => x.EmpresaId == empresaId && x.Id == fila.CarreraId, ct);
            c.Nombre = fila.Nombre; c.Mensualidad = fila.Mensualidad!.Value; c.Version = Guid.NewGuid();
        }
        var resultado = new { nuevas = revision.Nuevas, actualizadas = revision.Actualizadas, omitidas = revision.Omitidas, registros = revision.Filas };
        db.Add(new EduLote { EmpresaId = empresaId, SolicitudId = p.SolicitudId.Value, Huella = huella, Usuario = actor, ResultadoJson = JsonSerializer.Serialize(resultado) });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return resultado;
    });
}
