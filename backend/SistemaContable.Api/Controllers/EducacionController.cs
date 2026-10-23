using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Comunicacion;
using SistemaContable.Api.Services.Educacion;
namespace SistemaContable.Api.Controllers;

public sealed record EstudianteEducacionRequest(string Codigo, string Nombre, string Programa, string Correo, string Telefono, bool Activo = true, bool RecibirRecordatorios = true, Guid? CarreraId = null, Guid? PeriodoId = null);
public sealed record ConfiguracionEducacionRequest(Guid? CuentaCobrarId, Guid? CuentaIngresoId, Guid? CuentaIngresoMoraId, bool RecordatoriosActivos, Guid? UsuarioCorreoId, int HoraRecordatorio = 9);
public sealed record CargoEducacionRequest(Guid EstudianteId, DateOnly Mes, [property:JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]decimal Mensualidad, Guid SolicitudId, string Concepto = "Mensualidad", Guid? PeriodoId = null, DateOnly? Vencimiento = null);
public sealed record PagoEducacionRequest(Guid CargoId, Guid SolicitudId, [property:JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]decimal Mensualidad, [property:JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]decimal Mora, Guid CuentaCajaId, string Metodo, string Referencia);
public sealed record AnularEducacionRequest(string Motivo);

[ApiController, Route("api/empresas/{empresaId:guid}/educacion")]
public sealed partial class EducacionController(ApplicationDbContext db) : ControllerBase
{
    static DateOnly Hoy => SaldoEducacion.Hoy;
    static bool Dinero(decimal importe) => importe >= 0 && importe <= 999999999m && decimal.Round(importe, 2) == importe;
    async Task<string> Actor(CancellationToken ct) => await db.Usuarios.Where(x => x.Id == Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!) && x.Activo).Select(x => x.NombreUsuario).SingleAsync(ct);
    async Task Lock(Guid empresa, CancellationToken ct)
    {
        foreach (var recurso in new[] { "documentos-venta-" + empresa, "inventario-movimientos-" + empresa, "educacion-" + empresa })
            await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Operaciones ocupadas',1;", ct);
        if (!await db.Empresas.AnyAsync(x => x.Id == empresa && x.Activa, ct)) throw new InvalidOperationException("Empresa inactiva.");
    }
    async Task Cuenta(Guid empresa, Guid id, TipoCuenta tipo, CancellationToken ct)
    {
        if (!await db.CuentasContables.AnyAsync(x => x.EmpresaId == empresa && x.Id == id && x.Activa && x.Tipo == tipo && !db.CuentasContables.Any(h => h.CuentaPadreId == x.Id), ct)) throw new ArgumentException("Selecciona cuentas activas de movimiento, del tipo indicado y de esta empresa.");
    }
    async Task<AsientoContable> Asiento(Guid empresa, string concepto, string actor, List<(Guid Cuenta, decimal Debe, decimal Haber, decimal DebeOriginal, decimal HaberOriginal)> lineas, CancellationToken ct)
    {
        var a = await new CobrosVentaController(db).Asiento(empresa, concepto, actor, lineas, "GTQ", 1, ct);
        a.TipoDocumento = "Educacion"; await db.SaveChangesAsync(ct); return a;
    }
    [HttpGet("estudiantes")]
    public async Task<IActionResult> Estudiantes(Guid empresaId, CancellationToken ct, string? buscar = null, Guid? carreraId = null, DateOnly? mes = null)
    {
        var q = db.Set<EduEstudiante>().AsNoTracking().Where(x => x.EmpresaId == empresaId);
        if (carreraId.HasValue) q = q.Where(x => x.CarreraId == carreraId && x.Activo);
        if (!string.IsNullOrWhiteSpace(buscar)) q = q.Where(x => x.Codigo.Contains(buscar) || x.Nombre.Contains(buscar) || x.Programa.Contains(buscar));
        if (mes.HasValue) return Ok(await q.OrderBy(x => db.Set<EduCargo>().Any(c => c.EmpresaId == empresaId && c.EstudianteId == x.Id && c.Mes == mes && !c.Anulado)).ThenBy(x => x.Nombre).Take(200).ToListAsync(ct));
        return Ok(await q.OrderBy(x => x.Nombre).Take(200).ToListAsync(ct));
    }
    [HttpPost("estudiantes")]
    public Task<IActionResult> CrearEstudiante(Guid empresaId, EstudianteEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        ValidarEstudiante(p); await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        if (await db.Set<EduEstudiante>().AnyAsync(x => x.EmpresaId == empresaId && x.Codigo == p.Codigo.Trim(), ct)) throw new ArgumentException("Ya existe ese código de estudiante.");
        var e = new EduEstudiante { EmpresaId = empresaId }; await Aplicar(e, p, ct); db.Add(e); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return e;
    });
    [HttpPut("estudiantes/{id:guid}")]
    public Task<IActionResult> EditarEstudiante(Guid empresaId, Guid id, EstudianteEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        ValidarEstudiante(p); await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        var e = await db.Set<EduEstudiante>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct) ?? throw new ArgumentException("Estudiante inexistente.");
        if (await db.Set<EduEstudiante>().AnyAsync(x => x.EmpresaId == empresaId && x.Id != id && x.Codigo == p.Codigo.Trim(), ct)) throw new ArgumentException("Ya existe ese código de estudiante.");
        await Aplicar(e, p, ct); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return e;
    });
    static void ValidarEstudiante(EstudianteEducacionRequest p)
    {
        if (string.IsNullOrWhiteSpace(p.Codigo) || p.Codigo.Length > 30 || string.IsNullOrWhiteSpace(p.Nombre) || p.Nombre.Length > 200 || p.Programa == null || p.Programa.Length > 160 || p.Correo == null || p.Correo.Length > 254 || p.Correo.Trim() != "" && !RecordatoriosEducacion.Email(p.Correo.Trim()) || p.Telefono == null || p.Telefono.Length > 30) throw new ArgumentException("Revisa código, nombre, programa y correo del estudiante.");
    }
    async Task Aplicar(EduEstudiante e, EstudianteEducacionRequest p, CancellationToken ct) {
        var carrera = p.CarreraId == null ? null : await db.Set<EduCarrera>().SingleOrDefaultAsync(x => x.EmpresaId == e.EmpresaId && x.Id == p.CarreraId, ct) ?? throw new ArgumentException("La carrera no pertenece a esta empresa.");
        if (carrera != null && !carrera.Activa && e.CarreraId != carrera.Id) throw new ArgumentException("Selecciona una carrera activa.");
        var periodo = p.PeriodoId == null ? null : await db.Set<EduPeriodo>().SingleOrDefaultAsync(x=>x.EmpresaId==e.EmpresaId && x.Id==p.PeriodoId && x.CarreraId==p.CarreraId,ct) ?? throw new ArgumentException("El período no pertenece a la carrera seleccionada.");
        e.PeriodoId = periodo?.Id;
        e.Codigo = p.Codigo.Trim(); e.Nombre = p.Nombre.Trim(); e.Programa = carrera?.Nombre ?? p.Programa.Trim(); e.CarreraId = carrera?.Id; e.Correo = p.Correo.Trim(); e.Telefono = p.Telefono.Trim(); e.Activo = p.Activo; e.RecibirRecordatorios = p.RecibirRecordatorios;
    }

    [HttpGet("configuracion"), Authorize(Policy = "SuperUsuario")]
    public async Task<IActionResult> Configuracion(Guid empresaId, CancellationToken ct) => Ok(new
    {
        configuracion = await db.Set<EduConfiguracion>().AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct),
        cuentas = await db.CuentasContables.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.Activa && (x.Tipo == TipoCuenta.Activo || x.Tipo == TipoCuenta.Ingreso) && !db.CuentasContables.Any(h => h.CuentaPadreId == x.Id)).OrderBy(x => x.Codigo).Select(x => new { x.Id, x.Codigo, x.Nombre, tipo = x.Tipo.ToString() }).ToListAsync(ct),
        remitentes = await (from c in db.CuentasCorreo.AsNoTracking() join u in db.Usuarios.AsNoTracking() on c.UsuarioId equals u.Id where c.EmpresaId == empresaId && c.Activa && u.Activo && !u.Bloqueado && (u.EmpresaId == null || u.EmpresaId == empresaId) && (u.EsSuperUsuario || db.UsuarioEmpresas.Any(m => m.EmpresaId == empresaId && m.UsuarioId == u.Id && m.Activo)) select new { usuarioId = u.Id, u.Nombre, c.Direccion }).ToListAsync(ct)
    });
    [HttpPut("configuracion"), Authorize(Policy = "SuperUsuario")]
    public Task<IActionResult> GuardarConfiguracion(Guid empresaId, ConfiguracionEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        if (p.HoraRecordatorio is < 0 or > 23) throw new ArgumentException("La hora debe estar entre 0 y 23, hora de Guatemala.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        if (p.CuentaCobrarId.HasValue) await Cuenta(empresaId, p.CuentaCobrarId.Value, TipoCuenta.Activo, ct);
        if (p.CuentaIngresoId.HasValue) await Cuenta(empresaId, p.CuentaIngresoId.Value, TipoCuenta.Ingreso, ct);
        if (p.CuentaIngresoMoraId.HasValue) await Cuenta(empresaId, p.CuentaIngresoMoraId.Value, TipoCuenta.Ingreso, ct);
        if (p.CuentaIngresoId != null && p.CuentaIngresoId == p.CuentaIngresoMoraId) throw new ArgumentException("Utiliza cuentas distintas para ingresos de mensualidad y mora.");
        if (p.UsuarioCorreoId != null && !await (from c in db.CuentasCorreo join u in db.Usuarios on c.UsuarioId equals u.Id where c.EmpresaId == empresaId && c.UsuarioId == p.UsuarioCorreoId && c.Activa && u.Activo && !u.Bloqueado && (u.EmpresaId == null || u.EmpresaId == empresaId) && (u.EsSuperUsuario || db.UsuarioEmpresas.Any(m => m.EmpresaId == empresaId && m.UsuarioId == u.Id && m.Activo)) select c.Id).AnyAsync(ct)) throw new ArgumentException("Selecciona una cuenta de correo activa y autorizada de esta empresa.");
        if (p.RecordatoriosActivos && p.UsuarioCorreoId == null) throw new ArgumentException("Selecciona el remitente antes de activar los avisos.");
        if (p.RecordatoriosActivos)
        {
            var cuentaCorreo = await db.CuentasCorreo.AsNoTracking().SingleAsync(x => x.EmpresaId == empresaId && x.UsuarioId == p.UsuarioCorreoId && x.Activa, ct);
            if (!RecordatoriosEducacion.Email(cuentaCorreo.Direccion) || (cuentaCorreo.Proveedor == "Outlook" ? cuentaCorreo.RefreshToken == "" : cuentaCorreo.Secreto == "")) throw new ArgumentException("La cuenta remitente debe tener una dirección y autorización de correo configuradas.");
            var autorizacion = new InicioController(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, p.UsuarioCorreoId!.Value.ToString())], "validacion")) } } };
            if (!await autorizacion.Puede(empresaId, "educacion.ver", ct) || !await autorizacion.Puede(empresaId, "educacion.recordatorios", ct)) throw new ArgumentException("El remitente necesita permisos de consulta de Educación y envío de recordatorios.");
        }
        var c0 = await db.Set<EduConfiguracion>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct);
        if (c0 == null) { c0 = new() { EmpresaId = empresaId }; db.Add(c0); }
        c0.CuentaCobrarId = p.CuentaCobrarId; c0.CuentaIngresoId = p.CuentaIngresoId; c0.CuentaIngresoMoraId = p.CuentaIngresoMoraId; c0.RecordatoriosActivos = p.RecordatoriosActivos; c0.UsuarioCorreoId = p.UsuarioCorreoId; c0.HoraRecordatorio = p.HoraRecordatorio;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return c0;
    });
    [HttpGet("cuenta-cobro")]
    public Task<IActionResult> CuentaCobroEducacion(Guid empresaId, string metodo, CancellationToken ct) => Ejecutar(async () => {
        var id = await new CobrosVentaController(db).CuentaCobroAutomatica(empresaId, "GTQ", metodo, ct);
        return await db.CuentasContables.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.Id == id).Select(x => new { x.Id, x.Codigo, x.Nombre }).SingleAsync(ct);
    });
    [HttpGet("cajas")]
    public async Task<IActionResult> Cajas(Guid empresaId, CancellationToken ct) => Ok(await db.CuentasContables.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.Activa && x.Tipo == TipoCuenta.Activo && !db.CuentasContables.Any(h => h.CuentaPadreId == x.Id)).OrderBy(x => x.Codigo).Select(x => new { x.Id, x.Codigo, x.Nombre }).ToListAsync(ct));

    [HttpGet("estudiantes/{id:guid}/estado")]
    public async Task<IActionResult> Estado(Guid empresaId, Guid id, CancellationToken ct)
    {
        var e = await db.Set<EduEstudiante>().AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct); if (e == null) return NotFound();
        var cargos = await db.Set<EduCargo>().AsNoTracking().Where(x => x.EmpresaId == empresaId && x.EstudianteId == id).OrderBy(x => x.Mes).ToListAsync(ct);
        var pagos = await db.Set<EduPago>().AsNoTracking().Where(x => x.EmpresaId == empresaId && db.Set<EduCargo>().Any(c => c.Id == x.CargoId && c.EmpresaId == empresaId && c.EstudianteId == id)).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        return Ok(new { estudiante = e, fecha = Hoy, empresa = await db.Empresas.Where(x => x.Id == empresaId).Select(x => x.Nombre).SingleAsync(ct), solvencia = SolvenciaEducacion.Calcular(cargos,pagos,Hoy), cargos = cargos.Select(c => new { cargo = c, saldo = SaldoEducacion.Calcular(c, pagos, Hoy) }), pagos });
    }
    [HttpPost("cargos")]
    public Task<IActionResult> CrearCargo(Guid empresaId, CargoEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        if (p.Concepto is not ("Mensualidad" or "Inscripcion" or "Graduacion") || p.SolicitudId == Guid.Empty || p.Mes.Day != 1 || p.Mes.Year < 2000 || p.Mes.Year > Hoy.Year + 2 || !Dinero(p.Mensualidad) || p.Mensualidad == 0) throw new ArgumentException("Indica mes, mensualidad positiva y solicitud válida.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct); var actor = await Actor(ct);
        var resultado = await GenerarCargo(empresaId, p, actor, ct); await tx.CommitAsync(ct); return resultado;
    });
    async Task<EduCargo> GenerarCargo(Guid empresaId, CargoEducacionRequest p, string actor, CancellationToken ct)
    {
        var previo = await db.Set<EduCargo>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.SolicitudId == p.SolicitudId, ct);
        if (previo != null) { if (previo.EstudianteId != p.EstudianteId || previo.Mes != p.Mes || previo.Mensualidad != p.Mensualidad || previo.Concepto != p.Concepto || previo.PeriodoId != p.PeriodoId || (previo.Vencimiento ?? previo.Mes.AddDays(15)) != (p.Vencimiento ?? (p.Concepto == "Mensualidad" ? p.Mes.AddDays(15) : Hoy)) || previo.Usuario != actor) throw new InvalidOperationException("Solicitud usada con otros datos."); return previo; }
        var estudiante = await db.Set<EduEstudiante>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == p.EstudianteId && x.Activo, ct) ?? throw new ArgumentException("Selecciona un estudiante activo de esta empresa.");
        var periodo=p.PeriodoId==null?null:await db.Set<EduPeriodo>().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==p.PeriodoId&&x.CarreraId==estudiante.CarreraId,ct)??throw new ArgumentException("El período no pertenece a la carrera del estudiante.");
        if(p.Concepto!="Mensualidad"&&periodo==null)throw new ArgumentException("Selecciona el período del cargo único.");
        if(p.Concepto=="Mensualidad"&&periodo!=null&&(p.Mes<new DateOnly(periodo.Inicio.Year,periodo.Inicio.Month,1)||p.Mes>new DateOnly(periodo.Fin.Year,periodo.Fin.Month,1)))throw new ArgumentException("El mes no pertenece al período.");
        var vencimiento=p.Vencimiento??(p.Concepto=="Mensualidad"?p.Mes.AddDays(15):Hoy);
        if(p.Concepto!="Mensualidad"&&(vencimiento.Year!=p.Mes.Year||vencimiento.Month!=p.Mes.Month))throw new ArgumentException("El mes del cargo debe coincidir con su vencimiento.");
        if(p.Concepto=="Mensualidad"&&vencimiento!=p.Mes.AddDays(15)||vencimiento.Year<2000||vencimiento.Year>Hoy.Year+2)throw new ArgumentException("Revisa el vencimiento. Las mensualidades vencen el día 16.");
        if(await db.Set<EduCargo>().AnyAsync(x=>x.EmpresaId==empresaId&&x.EstudianteId==p.EstudianteId&&x.PeriodoId==p.PeriodoId&&x.Concepto==p.Concepto&&!x.Anulado&&(p.Concepto!="Mensualidad"||x.Mes==p.Mes),ct))throw new ArgumentException("Ya existe ese cargo vigente para el estudiante y período.");
        var config = await db.Set<EduConfiguracion>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct);
        if (config?.CuentaCobrarId == null || config.CuentaIngresoId == null || config.CuentaIngresoMoraId == null) throw new InvalidOperationException("El propietario debe configurar las cuentas contables de Educación antes de generar mensualidades.");
        await Cuenta(empresaId, config.CuentaCobrarId.Value, TipoCuenta.Activo, ct); await Cuenta(empresaId, config.CuentaIngresoId.Value, TipoCuenta.Ingreso, ct); await Cuenta(empresaId, config.CuentaIngresoMoraId.Value, TipoCuenta.Ingreso, ct);
        var a = await Asiento(empresaId, $"{p.Concepto} {estudiante.Codigo} {p.Mes:MM/yyyy}", actor, [(config.CuentaCobrarId.Value, p.Mensualidad, 0, p.Mensualidad, 0), (config.CuentaIngresoId.Value, 0, p.Mensualidad, 0, p.Mensualidad)], ct);
        var cargo = new EduCargo { EmpresaId = empresaId, EstudianteId = p.EstudianteId, CarreraId = estudiante.CarreraId, PeriodoId = p.PeriodoId, PeriodoNombre = periodo?.Nombre ?? "", Concepto = p.Concepto, Vencimiento = vencimiento, Mes = p.Mes, Mensualidad = p.Mensualidad, SolicitudId = p.SolicitudId, Usuario = actor, AsientoId = a.Id, CuentaCobrarId = config.CuentaCobrarId.Value, CuentaIngresoMoraId = config.CuentaIngresoMoraId.Value };
        db.Add(cargo); await db.SaveChangesAsync(ct); return cargo;
    }
    [HttpPost("pagos")]
    public Task<IActionResult> RegistrarPago(Guid empresaId, PagoEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        if (p.SolicitudId == Guid.Empty || !Dinero(p.Mensualidad) || !Dinero(p.Mora) || p.Mensualidad + p.Mora <= 0 || p.Metodo is not ("Efectivo" or "Transferencia" or "Cheque" or "TarjetaDebito" or "TarjetaCredito") || string.IsNullOrWhiteSpace(p.Referencia) || p.Referencia.Length > 100) throw new ArgumentException("Indica importes válidos, método y referencia del pago.");
        var huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(p))));
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct); var actor = await Actor(ct);
        var previo = await db.Set<EduPago>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.SolicitudId == p.SolicitudId, ct);
        if (previo != null) { if (previo.Huella != huella || previo.Usuario != actor) throw new InvalidOperationException("Solicitud usada con otros datos."); return previo; }
        var cargo = await db.Set<EduCargo>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == p.CargoId && !x.Anulado, ct) ?? throw new ArgumentException("Mensualidad inexistente o anulada.");
        var pagos = await db.Set<EduPago>().Where(x => x.EmpresaId == empresaId && x.CargoId == cargo.Id).ToListAsync(ct);
        var saldo = SaldoEducacion.Calcular(cargo, pagos, Hoy);
        if (p.Mensualidad > saldo.Mensualidad || p.Mora > saldo.Mora) throw new ArgumentException("El abono supera el saldo del concepto seleccionado. Actualiza el estado de cuenta.");
        var cuentaAutomatica = await new CobrosVentaController(db).CuentaCobroAutomatica(empresaId, "GTQ", p.Metodo, ct);
        if (p.CuentaCajaId != Guid.Empty && p.CuentaCajaId != cuentaAutomatica) throw new ArgumentException("La cuenta receptora no corresponde al método de pago. Actualiza e intenta nuevamente.");
        p = p with { CuentaCajaId = cuentaAutomatica };
        await Cuenta(empresaId, p.CuentaCajaId, TipoCuenta.Activo, ct); await Cuenta(empresaId, cargo.CuentaCobrarId, TipoCuenta.Activo, ct); await Cuenta(empresaId, cargo.CuentaIngresoMoraId, TipoCuenta.Ingreso, ct);
        if (p.CuentaCajaId == cargo.CuentaCobrarId) throw new ArgumentException("La caja o banco debe ser distinta de la cuenta por cobrar.");
        var numero = "ED-" + (await db.Set<EduPago>().CountAsync(x => x.EmpresaId == empresaId, ct) + 1).ToString("D7");
        // Principal contra la cuenta por cobrar; la mora se reconoce como ingreso al cobrarse.
        var a = await Asiento(empresaId, "Recibo educación " + numero, actor, [(p.CuentaCajaId, p.Mensualidad + p.Mora, 0, p.Mensualidad + p.Mora, 0), (cargo.CuentaCobrarId, 0, p.Mensualidad, 0, p.Mensualidad), (cargo.CuentaIngresoMoraId, 0, p.Mora, 0, p.Mora)], ct);
        var pago = new EduPago { EmpresaId = empresaId, CargoId = cargo.Id, SolicitudId = p.SolicitudId, Huella = huella, Numero = numero, Fecha = Hoy, Mensualidad = p.Mensualidad, Mora = p.Mora, CuentaCajaId = p.CuentaCajaId, AsientoId = a.Id, Metodo = p.Metodo, Referencia = p.Referencia.Trim(), Usuario = actor };
        pago.SaldoMensualidadDespues = saldo.Mensualidad - p.Mensualidad;
        pago.SaldoMoraDespues = saldo.Mora - p.Mora;
        db.Add(pago); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return pago;
    });
    [HttpPost("pagos/{id:guid}/anular")]
    public Task<IActionResult> AnularPago(Guid empresaId, Guid id, AnularEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        ValidarMotivo(p); await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        var pago = await db.Set<EduPago>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct) ?? throw new ArgumentException("Pago inexistente.");
        if (!pago.Anulado) { var actor = await Actor(ct); await AnularAsiento(empresaId, pago.AsientoId, p.Motivo.Trim(), actor, ct); pago.Anulado = true; pago.MotivoAnulacion = p.Motivo.Trim(); pago.AnuladoPor = actor; await db.SaveChangesAsync(ct); }
        await tx.CommitAsync(ct); return pago;
    });
    [HttpPost("cargos/{id:guid}/anular")]
    public Task<IActionResult> AnularCargo(Guid empresaId, Guid id, AnularEducacionRequest p, CancellationToken ct) => Ejecutar(async () =>
    {
        ValidarMotivo(p); await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); await Lock(empresaId, ct);
        var cargo = await db.Set<EduCargo>().SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct) ?? throw new ArgumentException("Cargo inexistente.");
        if (!cargo.Anulado) { if (await db.Set<EduPago>().AnyAsync(x => x.EmpresaId == empresaId && x.CargoId == id && !x.Anulado, ct)) throw new InvalidOperationException("Primero anula los pagos vigentes de esta mensualidad."); var actor = await Actor(ct); await AnularAsiento(empresaId, cargo.AsientoId, p.Motivo.Trim(), actor, ct); cargo.Anulado = true; cargo.MotivoAnulacion = p.Motivo.Trim(); cargo.AnuladoPor = actor; await db.SaveChangesAsync(ct); }
        await tx.CommitAsync(ct); return cargo;
    });
    static void ValidarMotivo(AnularEducacionRequest p) { if (string.IsNullOrWhiteSpace(p.Motivo) || p.Motivo.Length > 500) throw new ArgumentException("Indica un motivo de anulación de hasta 500 caracteres."); }
    async Task AnularAsiento(Guid empresa, Guid id, string motivo, string actor, CancellationToken ct)
    {
        var a = await db.AsientosContables.SingleAsync(x => x.EmpresaId == empresa && x.Id == id, ct);
        if (await db.PeriodosContables.AnyAsync(x => x.Id == a.PeriodoContableId && x.EmpresaId == empresa && x.Cerrado, ct)) throw new InvalidOperationException("No se puede anular en un período cerrado.");
        a.Anulado = true; a.MotivoAnulacion = motivo; a.AnuladoPor = actor; a.FechaAnulacionUtc = DateTimeOffset.UtcNow;
    }
    [HttpGet("avisos"), Authorize(Policy = "SuperUsuario")]
    public async Task<IActionResult> Avisos(Guid empresaId, CancellationToken ct) => Ok(await db.CorreosProgramados.AsNoTracking().Where(x => x.EmpresaId == empresaId && x.TipoOrigen == RecordatoriosEducacion.Tipo).OrderByDescending(x => x.EnviarUtc).Take(100).Select(x => new { x.Id, x.OrigenId, x.Destinatario, x.Asunto, x.EnviarUtc, x.Estado, x.Error, x.EnviadoUtc }).ToListAsync(ct));
    async Task<IActionResult> Ejecutar(Func<Task<object>> accion)
    {
        try { return Ok(await accion()); }
        catch (ArgumentException e) { return Problem(statusCode: 400, detail: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, detail: e.Message); }
    }
}

