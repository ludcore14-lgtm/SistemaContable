using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Educacion;
using SistemaContable.Api.Services.Seguridad;
namespace SistemaContable.Api.Services.Comunicacion;

public static class RecordatoriosEducacion
{
    public const string Tipo = "ColegiaturaDiaria";
    public static bool Email(string? valor) => !string.IsNullOrWhiteSpace(valor) && valor.Length <= 254 && MailAddress.TryCreate(valor, out var correo) && correo.Address == valor.Trim() && !valor.Contains('\r') && !valor.Contains('\n');
    public static DateOnly Fecha(DateTimeOffset ahora) => DateOnly.FromDateTime(ahora.ToOffset(TimeSpan.FromHours(-6)).DateTime);
    public static DateTimeOffset Hora(DateOnly fecha, int hora) => new(fecha.ToDateTime(new TimeOnly(hora, 0)), TimeSpan.FromHours(-6));
    static async Task<bool> Autorizado(ApplicationDbContext db, EduConfiguracion c, IConfiguration config, CancellationToken ct)
    {
        if (!c.RecordatoriosActivos || c.UsuarioCorreoId == null || !await db.Empresas.AnyAsync(e => e.Id == c.EmpresaId && e.Activa, ct)) return false;
        var u = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Id == c.UsuarioCorreoId && x.Activo && !x.Bloqueado, ct);
        if (u == null || u.EmpresaId.HasValue && u.EmpresaId != c.EmpresaId || !u.EsSuperUsuario && !await db.UsuarioEmpresas.AnyAsync(x => x.EmpresaId == c.EmpresaId && x.UsuarioId == u.Id && x.Activo, ct)) return false;
        var cuenta = await db.CuentasCorreo.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == c.EmpresaId && x.UsuarioId == u.Id && x.Activa, ct);
        if (cuenta == null || !Email(cuenta.Direccion) || (cuenta.Proveedor == "Outlook" ? cuenta.RefreshToken == "" : cuenta.Secreto == "")) return false;
        var inicio = new InicioController(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, u.Id.ToString())], "worker")) } } };
        if (!await inicio.Puede(c.EmpresaId, "educacion.ver", ct) || !await inicio.Puede(c.EmpresaId, "educacion.recordatorios", ct)) return false;
        try
        {
            var licencia = await new LicenciasService(db, config).Leer(c.EmpresaId, ct);
            return licencia == null || PoliticaLicencia.Permite(licencia, "educacion") && PoliticaLicencia.Estado(licencia, SaldoEducacion.Hoy) is "vigente" or "gracia";
        }
        catch (ArgumentException) { return false; }
    }
    public static async Task<(string Asunto, string Mensaje)?> Texto(ApplicationDbContext db, EduEstudiante estudiante, DateOnly fecha, CancellationToken ct)
    {
        var cargos = await db.Set<EduCargo>().AsNoTracking().Where(x => x.EmpresaId == estudiante.EmpresaId && x.EstudianteId == estudiante.Id && !x.Anulado && x.Mes <= fecha).OrderBy(x => x.Mes).ToListAsync(ct);
        var pagos = await db.Set<EduPago>().AsNoTracking().Where(x => x.EmpresaId == estudiante.EmpresaId && !x.Anulado && db.Set<EduCargo>().Any(c => c.Id == x.CargoId && c.EmpresaId == estudiante.EmpresaId && c.EstudianteId == estudiante.Id)).ToListAsync(ct);
        var pendientes = cargos.Select(c => (Cargo: c, Saldo: SaldoEducacion.Calcular(c, pagos, fecha))).Where(x => x.Saldo.Mensualidad > 0 || x.Saldo.Mora > 0).ToList();
        if (pendientes.Count == 0) return null;
        var empresa = await db.Empresas.Where(x => x.Id == estudiante.EmpresaId).Select(x => x.Nombre).SingleAsync(ct);
        bool atraso = pendientes.Any(x => x.Saldo.Mora > 0 || x.Saldo.Mensualidad > 0 && fecha > (x.Cargo.Vencimiento ?? x.Cargo.Mes.AddDays(15)));
        string Q(decimal n) => "Q" + n.ToString("N2", CultureInfo.GetCultureInfo("es-GT"));
        var lineas = pendientes.Select(x => $"{x.Cargo.Concepto} {x.Cargo.Mes:MM/yyyy}: importe {Q(x.Saldo.Mensualidad)}; mora {Q(x.Saldo.Mora)}; fecha límite {(x.Cargo.Vencimiento ?? x.Cargo.Mes.AddDays(15)):dd/MM/yyyy}.");
        var mensualidad = pendientes.Sum(x => x.Saldo.Mensualidad); var mora = pendientes.Sum(x => x.Saldo.Mora);
        var titulo = atraso ? "Aviso de pago pendiente" : "Recordatorio de pago";
        var mensaje = $"Hola, {estudiante.Nombre}.\n\n{empresa}\n{titulo} al {fecha:dd/MM/yyyy}.\n\n" + string.Join("\n", lineas) + $"\n\nCargos pendientes: {Q(mensualidad)}\nMora pendiente: {Q(mora)}\nTotal pendiente: {Q(mensualidad + mora)}\n\nPuedes pagar ambas, solo la mensualidad o solo la mora. El pago se aplicará al concepto que indiques.\n";
        mensaje += atraso ? "La mora se calcula a Q15 diarios desde el día 17 hasta el cierre del mes de cada mensualidad, con un máximo de Q225 por mensualidad.\n" : "Este es un recordatorio normal; todavía estás dentro del plazo de pago de los cargos indicados.\n";
        mensaje += "\nSi acabas de pagar, comunícate con la administración para confirmar el registro. Para corregir el correo o dejar de recibir estos avisos, contacta a la administración de la institución.";
        return ($"{titulo} — {empresa}", mensaje);
    }
    public static async Task Sincronizar(ApplicationDbContext db, IConfiguration config, CancellationToken ct, DateTimeOffset? reloj = null)
    {
        var ahora = reloj ?? DateTimeOffset.UtcNow; var hoy = Fecha(ahora);
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'Kensei-Educacion-Avisos',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Avisos educativos ocupados',1;", ct);
        // Nunca recuperar avisos de días anteriores: un reinicio no genera una ráfaga de correos.
        var pendientes = await db.CorreosProgramados.Where(x => x.TipoOrigen == Tipo && x.Estado == "Pendiente").ToListAsync(ct);
        foreach (var p in pendientes) if (Fecha(p.EnviarUtc) != hoy || hoy.Day < 10) { p.Estado = "Cancelado"; p.Error = "Aviso fuera de su día de envío."; }
        if (hoy.Day >= 10)
        {
            var configuraciones = await db.Set<EduConfiguracion>().AsNoTracking().Where(x => x.RecordatoriosActivos && x.UsuarioCorreoId != null).ToListAsync(ct);
            foreach (var c in configuraciones)
            {
                if (c.HoraRecordatorio is < 0 or > 23 || ahora < Hora(hoy, c.HoraRecordatorio) || !await Autorizado(db, c, config, ct)) continue;
                var estudiantes = await db.Set<EduEstudiante>().AsNoTracking().Where(x => x.EmpresaId == c.EmpresaId && x.Activo && x.RecibirRecordatorios && x.Correo != "").ToListAsync(ct);
                foreach (var e in estudiantes)
                {
                    if (!Email(e.Correo) || await db.Set<EduAviso>().AnyAsync(x => x.EmpresaId == e.EmpresaId && x.EstudianteId == e.Id && x.Fecha == hoy, ct)) continue;
                    var texto = await Texto(db, e, hoy, ct); if (texto == null) continue;
                    var correo = new CorreoProgramado { EmpresaId = c.EmpresaId, UsuarioId = c.UsuarioCorreoId!.Value, Destinatario = e.Correo.Trim(), Asunto = texto.Value.Asunto, Mensaje = texto.Value.Mensaje, EnviarUtc = Hora(hoy, c.HoraRecordatorio), TipoOrigen = Tipo, OrigenId = e.Id };
                    db.CorreosProgramados.Add(correo);
                    db.Set<EduAviso>().Add(new() { EmpresaId = e.EmpresaId, EstudianteId = e.Id, Fecha = hoy, CorreoId = correo.Id });
                }
            }
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public static async Task<bool> Preparar(ApplicationDbContext db, IConfiguration config, CorreoProgramado correo, CancellationToken ct, DateTimeOffset? reloj = null)
    {
        var ahora = reloj ?? DateTimeOffset.UtcNow; var fecha = Fecha(ahora);
        var c = await db.Set<EduConfiguracion>().AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == correo.EmpresaId, ct);
        var e = await db.Set<EduEstudiante>().AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == correo.EmpresaId && x.Id == correo.OrigenId, ct);
        var aviso = await db.Set<EduAviso>().AsNoTracking().SingleOrDefaultAsync(x => x.CorreoId == correo.Id && x.EmpresaId == correo.EmpresaId && x.EstudianteId == correo.OrigenId && x.Fecha == fecha, ct);
        var valido = c != null && e != null && aviso != null && e.Activo && e.RecibirRecordatorios && Email(e.Correo) && correo.UsuarioId == c.UsuarioCorreoId && fecha.Day >= 10 && Fecha(correo.EnviarUtc) == fecha && ahora >= Hora(fecha, c.HoraRecordatorio) && await Autorizado(db, c, config, ct);
        var texto = valido ? await Texto(db, e!, fecha, ct) : null;
        if (texto == null) { correo.Estado = "Cancelado"; correo.Error = "Sin saldo pendiente o recordatorio, contacto, cuenta o acceso no vigente."; return false; }
        correo.Destinatario = e!.Correo.Trim(); correo.Asunto = texto.Value.Asunto; correo.Mensaje = texto.Value.Mensaje;
        return true;
    }
}
