using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Compras;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Compras;

public sealed class AnticiposProveedorService(ApplicationDbContext db)
{
    static DateOnly Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
    const decimal Max = 9999999999999999.99m;
    static decimal R(decimal n) => decimal.Round(n, 2, MidpointRounding.AwayFromZero);
    static string Hash(object o) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o))));
    static void Validar(Guid solicitud, DateOnly fecha) { if (solicitud == Guid.Empty || fecha == default || fecha > Hoy) throw new ArgumentException("Indica solicitud y fecha no futura."); }
    static void Importe(decimal n) { if (n <= 0 || n > Max || R(n) != n) throw new ArgumentException("Importe positivo con hasta dos decimales requerido."); }
    static bool Bajo(string c, string raiz) => c == raiz || c.StartsWith(raiz + ".", StringComparison.Ordinal);
    static bool CajaGtq(string c) => Bajo(c, "1.1.1.1") || Bajo(c, "1.1.2.1");
    // Nuevos códigos reservados, sin crear ni modificar cuentas automáticamente.
    static bool CuentaAnticipo(string c, string moneda) => Bajo(c, moneda == "GTQ" ? "1.1.6.1" : "1.1.6.2");

    async Task<IDbContextTransaction> Transaccion(Guid empresa, CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try {
            var recurso = "inventario-movimientos-" + empresa;
            await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Compras ocupadas', 1;", ct);
            return tx;
        } catch { await tx.DisposeAsync(); throw; }
    }
    async Task<Guid> Periodo(Guid empresa, DateOnly fecha, CancellationToken ct)
    {
        if (!await db.Empresas.AnyAsync(e => e.Id == empresa && e.Activa, ct)) throw new InvalidOperationException("Empresa inactiva.");
        var ids = await db.PeriodosContables.Where(p => p.EmpresaId == empresa && !p.Cerrado && p.FechaInicio <= fecha && p.FechaFin >= fecha).Select(p => p.Id).ToListAsync(ct);
        return ids.Count == 1 ? ids[0] : throw new InvalidOperationException("Se requiere un único período contable abierto.");
    }
    async Task<CuentaContable> Cuenta(Guid empresa, Guid id, TipoCuenta tipo, CancellationToken ct)
    {
        var c = await db.CuentasContables.AsNoTracking().SingleOrDefaultAsync(c => c.EmpresaId == empresa && c.Id == id && c.Activa && c.Tipo == tipo, ct);
        if (c == null || await db.CuentasContables.AnyAsync(h => h.CuentaPadreId == id, ct)) throw new InvalidOperationException("La cuenta debe pertenecer a la empresa, estar activa y ser de movimiento.");
        return c;
    }
    async Task<AsientoContable> Asiento(Guid empresa, Guid periodo, DateOnly fecha, string tipo, string referencia, string actor, CancellationToken ct)
    {
        var max = await db.AsientosContables.Where(a => a.EmpresaId == empresa).MaxAsync(a => (int?)a.Numero, ct) ?? 0;
        if (max == int.MaxValue) throw new InvalidOperationException("Numeración agotada.");
        var a = new AsientoContable { EmpresaId = empresa, PeriodoContableId = periodo, Numero = max + 1, Fecha = fecha, Concepto = tipo + " · " + referencia, TipoDocumento = tipo, DocumentoReferencia = referencia, CreatedBy = actor, Moneda = "GTQ", TipoCambio = 1, FechaTipoCambio = fecha, FuenteTipoCambio = "Documento de anticipo; valor contable GTQ" };
        db.AsientosContables.Add(a); return a;
    }
    void Linea(AsientoContable a, Guid cuenta, int n, decimal debe, decimal haber)
    {
        if (debe != 0 || haber != 0) db.DetallesAsiento.Add(new() { AsientoContableId = a.Id, CuentaContableId = cuenta, Linea = n, Debe = debe, Haber = haber, DebeOriginal = debe, HaberOriginal = haber });
    }
    Task<string> Actor(Guid usuario, CancellationToken ct) => db.Usuarios.Where(u => u.Id == usuario && u.Activo).Select(u => u.NombreUsuario).SingleAsync(ct);
    static void Reintento(string guardada, string actual) { if (guardada != actual) throw new InvalidOperationException("La solicitud ya se utilizó con otros datos."); }
    static void Confirmar(string? esperada, string actual) { if (esperada != actual) throw new InvalidOperationException("Los saldos o los datos cambiaron. Revisa nuevamente."); }
    async Task<(decimal Importe, decimal Gtq)> Disponible(AnticipoProveedor a, CancellationToken ct)
    {
        if (await db.ReversionesAnticipoProveedor.AnyAsync(r => r.EmpresaId == a.EmpresaId && r.AnticipoId == a.Id, ct)) throw new InvalidOperationException("El anticipo está revertido.");
        var q = SaldosCompra.AplicacionesVigentes(db, a.EmpresaId).Where(x => x.AnticipoId == a.Id);
        return (a.Importe - (await q.SumAsync(x => (decimal?)x.Importe, ct) ?? 0), a.ImporteGtq - (await q.SumAsync(x => (decimal?)x.AnticipoConsumidoGtq, ct) ?? 0));
    }
    async Task ValidarFechaAnticipo(AnticipoProveedor a, DateOnly fecha, CancellationToken ct)
    {
        if (fecha < a.Fecha || await db.AplicacionesAnticipoProveedor.AnyAsync(x => x.EmpresaId == a.EmpresaId && x.AnticipoId == a.Id && x.Fecha > fecha, ct) ||
            await (from r in db.ReversionesAnticipoProveedor join x in db.AplicacionesAnticipoProveedor on r.AplicacionId equals x.Id where r.EmpresaId == a.EmpresaId && x.AnticipoId == a.Id && r.Fecha > fecha select r.Id).AnyAsync(ct))
            throw new ArgumentException("La fecha no puede preceder al anticipo ni a sus operaciones.");
        if (!await db.AsientosContables.AnyAsync(x => x.EmpresaId == a.EmpresaId && x.Id == a.AsientoId && !x.Anulado, ct)) throw new InvalidOperationException("El asiento del anticipo no está vigente.");
    }

    public async Task<object> Opciones(Guid empresa, CancellationToken ct)
    {
        var cuentas = await db.CuentasContables.AsNoTracking().Where(c => c.EmpresaId == empresa && c.Activa && c.Tipo == TipoCuenta.Activo && !db.CuentasContables.Any(h => h.CuentaPadreId == c.Id)).OrderBy(c => c.Codigo).Select(c => new { c.Id, c.Codigo, c.Nombre }).ToListAsync(ct);
        return new { fecha = Hoy,
            proveedores = await db.Proveedores.AsNoTracking().Where(p => p.EmpresaId == empresa && p.Activo).OrderBy(p => p.Nombre).Select(p => new { p.Id, p.Codigo, p.Nombre, p.Identificacion, p.MonedaPreferida }).ToListAsync(ct),
            cuentasSalida = cuentas.Where(c => CajaGtq(c.Codigo)),
            cuentasAnticipo = cuentas.Where(c => CuentaAnticipo(c.Codigo, "GTQ") || CuentaAnticipo(c.Codigo, "USD")),
            facturas = await SaldosCompra.Consultar(db, empresa).Where(f => f.Pendiente > 0).OrderBy(f => f.Vencimiento).ThenBy(f => f.Id).Take(200).ToListAsync(ct) };
    }

    public async Task<object> Historial(Guid empresa, int pagina, CancellationToken ct)
    {
        if (pagina < 1 || pagina > 1000000) throw new ArgumentException("Página inválida.");
        var vigentes = SaldosCompra.AplicacionesVigentes(db, empresa);
        var q = from a in db.AnticiposProveedor.AsNoTracking() join p in db.Proveedores on a.ProveedorId equals p.Id where a.EmpresaId == empresa
            let revertido = db.ReversionesAnticipoProveedor.Any(r => r.EmpresaId == empresa && r.AnticipoId == a.Id)
            select new { a.Id, a.ProveedorId, proveedor = p.Nombre, a.Fecha, a.Moneda, a.Referencia, a.Importe, a.ImporteGtq, a.Usuario, a.CreatedAtUtc,
                revertido,
                disponible = revertido ? 0 : a.Importe - (vigentes.Where(x => x.AnticipoId == a.Id).Sum(x => (decimal?)x.Importe) ?? 0),
                aplicaciones = db.AplicacionesAnticipoProveedor.Where(x => x.EmpresaId == empresa && x.AnticipoId == a.Id).Select(x => new { x.Id, x.FacturaId, x.Fecha, x.Importe, x.DeudaCanceladaGtq, x.AnticipoConsumidoGtq, x.DiferenciaGtq, x.Usuario, revertida = db.ReversionesAnticipoProveedor.Any(r => r.EmpresaId == empresa && r.AplicacionId == x.Id) }).ToList() };
        return new { pagina, total = await q.CountAsync(ct), items = await q.OrderByDescending(a => a.CreatedAtUtc).ThenBy(a => a.Id).Skip((pagina - 1) * 50).Take(50).ToListAsync(ct) };
    }

    public async Task<object> Registrar(Guid empresa, Guid usuario, AnticipoProveedorRequest p, bool confirmar, CancellationToken ct)
    {
        Validar(p.SolicitudId, p.Fecha); Importe(p.Importe);
        p.Moneda = (p.Moneda ?? "").Trim().ToUpperInvariant(); p.Referencia = (p.Referencia ?? "").Trim().ToUpperInvariant();
        if (p.ProveedorId == Guid.Empty || p.Referencia.Length is 0 or >100 || p.Moneda is not ("GTQ" or "USD") || p.Metodo is not ("Transferencia" or "Cheque" or "Efectivo") || p.TipoCambio <= 0 || p.TipoCambio > 9999.999999m || decimal.Round(p.TipoCambio, 6) != p.TipoCambio || (p.Moneda == "GTQ" && p.TipoCambio != 1)) throw new ArgumentException("Revisa proveedor, referencia, moneda, medio y tipo de cambio.");
        var valor = R(p.Importe * p.TipoCambio); Importe(valor);
        var hash = Hash(new { empresa, usuario, p.SolicitudId, p.ProveedorId, p.Fecha, p.Moneda, p.Referencia, p.Metodo, p.Importe, p.TipoCambio, p.CuentaAnticipoId, p.CuentaSalidaId });
        await using var tx = await Transaccion(empresa, ct);
        var previo = await db.AnticiposProveedor.AsNoTracking().SingleOrDefaultAsync(a => a.EmpresaId == empresa && a.SolicitudId == p.SolicitudId, ct);
        if (previo != null) { Reintento(previo.HuellaSolicitud, hash); await tx.CommitAsync(ct); return new { registrado = true, anticipo = previo }; }
        var periodo = await Periodo(empresa, p.Fecha, ct);
        var proveedor = await db.Proveedores.AsNoTracking().SingleOrDefaultAsync(a => a.EmpresaId == empresa && a.Id == p.ProveedorId && a.Activo, ct) ?? throw new ArgumentException("Proveedor no encontrado o inactivo.");
        var salida = await Cuenta(empresa, p.CuentaSalidaId, TipoCuenta.Activo, ct); var activo = await Cuenta(empresa, p.CuentaAnticipoId, TipoCuenta.Activo, ct);
        if (!CajaGtq(salida.Codigo) || !CuentaAnticipo(activo.Codigo, p.Moneda)) throw new ArgumentException("Selecciona Caja/Banco GTQ y la cuenta de anticipos correspondiente a la moneda.");
        if (await db.AnticiposProveedor.AnyAsync(a => a.EmpresaId == empresa && a.CuentaSalidaId == salida.Id && a.Referencia == p.Referencia, ct) || await db.PagosProveedor.AnyAsync(a => a.EmpresaId == empresa && a.CuentaSalidaId == salida.Id && a.Referencia == p.Referencia, ct)) throw new InvalidOperationException("El comprobante ya está registrado en esa cuenta.");
        var huella = Hash(new { hash, periodo, proveedor.Nombre, activo.Id, activo.Codigo, salida = salida.Id, codigoSalida = salida.Codigo, valor });
        if (!confirmar) { await tx.CommitAsync(ct); return new { registrado = false, huella, proveedor = proveedor.Nombre, p.Moneda, p.Importe, importeGtq = valor, debe = activo.Codigo, haber = salida.Codigo }; }
        Confirmar(p.HuellaEsperada, huella);
        var actor = await Actor(usuario, ct); var asiento = await Asiento(empresa, periodo, p.Fecha, "AnticipoProveedor", p.Referencia, actor, ct);
        Linea(asiento, activo.Id, 1, valor, 0); Linea(asiento, salida.Id, 2, 0, valor);
        var anticipo = new AnticipoProveedor { EmpresaId = empresa, ProveedorId = proveedor.Id, SolicitudId = p.SolicitudId, AsientoId = asiento.Id, CuentaAnticipoId = activo.Id, CuentaSalidaId = salida.Id, Fecha = p.Fecha, Moneda = p.Moneda, Importe = p.Importe, ImporteGtq = valor, TipoCambio = p.TipoCambio, Referencia = p.Referencia, Metodo = p.Metodo, Usuario = actor, HuellaSolicitud = hash };
        db.AnticiposProveedor.Add(anticipo); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return new { registrado = true, anticipo, asientoNumero = asiento.Numero };
    }

    public async Task<object> Aplicar(Guid empresa, Guid usuario, AplicacionAnticipoRequest p, bool confirmar, CancellationToken ct)
    {
        Validar(p.SolicitudId, p.Fecha); Importe(p.Importe);
        var hash = Hash(new { empresa, usuario, p.SolicitudId, p.AnticipoId, p.FacturaId, p.Fecha, p.Importe });
        await using var tx = await Transaccion(empresa, ct);
        var previo = await db.AplicacionesAnticipoProveedor.AsNoTracking().SingleOrDefaultAsync(a => a.EmpresaId == empresa && a.SolicitudId == p.SolicitudId, ct);
        if (previo != null) { Reintento(previo.HuellaSolicitud, hash); await tx.CommitAsync(ct); return new { registrado = true, aplicacion = previo }; }
        var periodo = await Periodo(empresa, p.Fecha, ct);
        var a = await db.AnticiposProveedor.AsNoTracking().SingleOrDefaultAsync(a => a.EmpresaId == empresa && a.Id == p.AnticipoId, ct) ?? throw new ArgumentException("Anticipo no encontrado en esta empresa.");
        var f = await db.FacturasCompra.AsNoTracking().SingleOrDefaultAsync(f => f.EmpresaId == empresa && f.Id == p.FacturaId, ct) ?? throw new ArgumentException("Factura no encontrada en esta empresa.");
        if (a.ProveedorId != f.ProveedorId || a.Moneda != f.Moneda || p.Fecha < f.FechaContable) throw new ArgumentException("La aplicación requiere el mismo proveedor, empresa y moneda, y fecha posterior a ambos documentos.");
        await ValidarFechaAnticipo(a, p.Fecha, ct); await SaldosCompra.ValidarFecha(db, empresa, f.Id, p.Fecha, ct); await SaldosCompra.ValidarValoracionUsd(db, empresa, f, ct);
        if (!await db.AsientosContables.AnyAsync(x => x.EmpresaId == empresa && x.Id == f.AsientoId && !x.Anulado, ct)) throw new InvalidOperationException("Factura no vigente.");
        var disponible = await Disponible(a, ct); var saldo = await SaldosCompra.Consultar(db, empresa).SingleAsync(x => x.Id == f.Id, ct);
        if (p.Importe > disponible.Importe || p.Importe > saldo.Pendiente) throw new InvalidOperationException("El importe supera el anticipo disponible o la deuda pendiente.");
        var consumido = p.Importe == disponible.Importe ? disponible.Gtq : R(disponible.Gtq * (p.Importe / disponible.Importe));
        var deuda = f.Moneda == "GTQ" ? p.Importe : p.Importe == saldo.Pendiente ? saldo.PendienteGtq : R(saldo.PendienteGtq * (p.Importe / saldo.Pendiente));
        if (consumido < 0 || deuda < 0 || consumido > Max || deuda > Max || (deuda == 0 && consumido == 0)) throw new InvalidOperationException("La aplicación no tiene valor contable válido.");
        var diferencia = consumido - deuda;
        var activo = await Cuenta(empresa, a.CuentaAnticipoId, TipoCuenta.Activo, ct); var pasivo = await Cuenta(empresa, f.CuentaProveedorId, TipoCuenta.Pasivo, ct);
        if (!CuentaAnticipo(activo.Codigo, a.Moneda)) throw new InvalidOperationException("La cuenta original ya no corresponde a anticipos de esta moneda.");
        CuentaContable? cambio = null;
        if (diferencia != 0) {
            var codigo = diferencia > 0 ? "6.2" : "4.3";
            var id = await db.CuentasContables.Where(c => c.EmpresaId == empresa && c.Codigo == codigo).Select(c => c.Id).SingleOrDefaultAsync(ct);
            cambio = await Cuenta(empresa, id, diferencia > 0 ? TipoCuenta.Gasto : TipoCuenta.Ingreso, ct);
        }
        var huella = Hash(new { hash, periodo, disponible, saldo.Pendiente, saldo.PendienteGtq, consumido, deuda, diferencia, activo.Id, pasivo = pasivo.Id, cambio = cambio?.Id });
        if (!confirmar) { await tx.CommitAsync(ct); return new { registrado = false, huella, anticipo = a.Referencia, factura = f.Referencia, a.Moneda, p.Importe, saldoDisponible = disponible.Importe, saldoFactura = saldo.Pendiente, anticipoConsumidoGtq = consumido, deudaCanceladaGtq = deuda, diferenciaGtq = diferencia }; }
        Confirmar(p.HuellaEsperada, huella);
        var actor = await Actor(usuario, ct); var asiento = await Asiento(empresa, periodo, p.Fecha, "AplicacionAnticipo", f.Referencia, actor, ct);
        Linea(asiento, pasivo.Id, 1, deuda, 0); Linea(asiento, activo.Id, 2, 0, consumido);
        if (cambio != null) Linea(asiento, cambio.Id, 3, diferencia > 0 ? diferencia : 0, diferencia < 0 ? -diferencia : 0);
        var aplicacion = new AplicacionAnticipoProveedor { EmpresaId = empresa, AnticipoId = a.Id, FacturaId = f.Id, SolicitudId = p.SolicitudId, AsientoId = asiento.Id, Fecha = p.Fecha, Importe = p.Importe, AnticipoConsumidoGtq = consumido, DeudaCanceladaGtq = deuda, DiferenciaGtq = diferencia, Usuario = actor, HuellaSolicitud = hash };
        db.AplicacionesAnticipoProveedor.Add(aplicacion); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return new { registrado = true, aplicacion, asientoNumero = asiento.Numero };
    }

    public async Task<object> Revertir(Guid empresa, Guid usuario, ReversionAnticipoRequest p, bool confirmar, CancellationToken ct)
    {
        Validar(p.SolicitudId, p.Fecha); p.Motivo = (p.Motivo ?? "").Trim();
        if ((p.AnticipoId == null) == (p.AplicacionId == null) || p.Motivo.Length is 0 or >300) throw new ArgumentException("Selecciona un anticipo o aplicación y un motivo de hasta 300 caracteres.");
        var hash = Hash(new { empresa, usuario, p.SolicitudId, p.AnticipoId, p.AplicacionId, p.Fecha, p.Motivo });
        await using var tx = await Transaccion(empresa, ct);
        var previo = await db.ReversionesAnticipoProveedor.AsNoTracking().SingleOrDefaultAsync(r => r.EmpresaId == empresa && r.SolicitudId == p.SolicitudId, ct);
        if (previo != null) { Reintento(previo.HuellaSolicitud, hash); await tx.CommitAsync(ct); return new { registrado = true, reversion = previo }; }
        var periodo = await Periodo(empresa, p.Fecha, ct);
        Guid originalId; string referencia; object saldos;
        if (p.AplicacionId != null) {
            var x = await db.AplicacionesAnticipoProveedor.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresa && x.Id == p.AplicacionId, ct) ?? throw new ArgumentException("Aplicación no encontrada.");
            if (p.Fecha < x.Fecha || await db.ReversionesAnticipoProveedor.AnyAsync(r => r.EmpresaId == empresa && r.AplicacionId == x.Id, ct)) throw new InvalidOperationException("Aplicación revertida o fecha anterior a la aplicación.");
            var a = await db.AnticiposProveedor.AsNoTracking().SingleAsync(a => a.EmpresaId == empresa && a.Id == x.AnticipoId, ct);
            var disponible = await Disponible(a, ct); await ValidarFechaAnticipo(a, p.Fecha, ct); await SaldosCompra.ValidarFecha(db, empresa, x.FacturaId, p.Fecha, ct);
            var factura = await SaldosCompra.Consultar(db, empresa).SingleAsync(f => f.Id == x.FacturaId, ct);
            saldos = new { disponible.Importe, disponible.Gtq, factura.Pendiente, factura.PendienteGtq };
            originalId = x.AsientoId; referencia = a.Referencia;
        } else {
            var a = await db.AnticiposProveedor.AsNoTracking().SingleOrDefaultAsync(a => a.EmpresaId == empresa && a.Id == p.AnticipoId, ct) ?? throw new ArgumentException("Anticipo no encontrado.");
            var disponible = await Disponible(a, ct); await ValidarFechaAnticipo(a, p.Fecha, ct); saldos = new { disponible.Importe, disponible.Gtq };
            if (await SaldosCompra.AplicacionesVigentes(db, empresa).AnyAsync(x => x.AnticipoId == a.Id, ct)) throw new InvalidOperationException("Revierte primero todas las aplicaciones vigentes del anticipo.");
            originalId = a.AsientoId; referencia = a.Referencia;
        }
        var original = await db.AsientosContables.AsNoTracking().SingleAsync(x => x.EmpresaId == empresa && x.Id == originalId, ct);
        if (original.Anulado) throw new InvalidOperationException("El asiento original no está vigente.");
        var lineas = await db.DetallesAsiento.AsNoTracking().Where(l => l.AsientoContableId == originalId).OrderBy(l => l.Linea).ToListAsync(ct);
        if (lineas.Count < 2 || lineas.Sum(l => l.Debe) <= 0 || lineas.Sum(l => l.Debe) != lineas.Sum(l => l.Haber)) throw new InvalidOperationException("Asiento original inválido.");
        foreach (var id in lineas.Select(l => l.CuentaContableId).Distinct()) {
            var tipo = await db.CuentasContables.Where(c => c.EmpresaId == empresa && c.Id == id).Select(c => c.Tipo).SingleAsync(ct); await Cuenta(empresa, id, tipo, ct);
        }
        var huella = Hash(new { hash, periodo, originalId, saldos, lineas = lineas.Select(l => new { l.Id, l.CuentaContableId, l.Debe, l.Haber, l.DebeOriginal, l.HaberOriginal }) });
        if (!confirmar) { await tx.CommitAsync(ct); return new { registrado = false, huella, referencia, p.Motivo, asientoOriginal = original.Numero, lineas = lineas.Select(l => new { l.CuentaContableId, debe = l.Haber, haber = l.Debe }) }; }
        Confirmar(p.HuellaEsperada, huella);
        var actor = await Actor(usuario, ct); var asiento = await Asiento(empresa, periodo, p.Fecha, "ReversionAnticipo", referencia, actor, ct);
        foreach (var l in lineas) db.DetallesAsiento.Add(new() { AsientoContableId = asiento.Id, CuentaContableId = l.CuentaContableId, Linea = l.Linea, Debe = l.Haber, Haber = l.Debe, DebeOriginal = l.HaberOriginal, HaberOriginal = l.DebeOriginal });
        var reversion = new ReversionAnticipoProveedor { EmpresaId = empresa, AnticipoId = p.AnticipoId, AplicacionId = p.AplicacionId, SolicitudId = p.SolicitudId, AsientoId = asiento.Id, Fecha = p.Fecha, Motivo = p.Motivo, Usuario = actor, HuellaSolicitud = hash };
        db.ReversionesAnticipoProveedor.Add(reversion); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return new { registrado = true, reversion, asientoNumero = asiento.Numero };
    }
}
