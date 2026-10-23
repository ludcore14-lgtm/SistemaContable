using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Compras;

public sealed class SaldoCompra
{
    public Guid Id { get; set; }
    public Guid ProveedorId { get; set; }
    public string Referencia { get; set; } = "";
    public string Moneda { get; set; } = "";
    public DateOnly Vencimiento { get; set; }
    public decimal Pendiente { get; set; }
    public decimal PendienteGtq { get; set; }
}

public static class SaldosCompra
{
    public static IQueryable<AplicacionAnticipoProveedor> AplicacionesVigentes(ApplicationDbContext db, Guid empresa, DateOnly? corte = null) =>
        db.AplicacionesAnticipoProveedor.AsNoTracking().Where(a => a.EmpresaId == empresa &&
            (corte == null || a.Fecha <= corte) && !db.ReversionesAnticipoProveedor.Any(r =>
                r.EmpresaId == empresa && r.AplicacionId == a.Id && (corte == null || r.Fecha <= corte)));

    public static IQueryable<SaldoCompra> Consultar(ApplicationDbContext db, Guid empresa, DateOnly? corte = null)
    {
        var anticipos = AplicacionesVigentes(db, empresa, corte);
        return db.FacturasCompra.AsNoTracking().Where(f => f.EmpresaId == empresa && (corte == null || f.FechaContable <= corte)).Select(f => new SaldoCompra
        {
            Id = f.Id, ProveedorId = f.ProveedorId, Referencia = f.Referencia, Moneda = f.Moneda, Vencimiento = f.Vencimiento,
            Pendiente = (db.AsientosContables.Any(a=>a.Id==f.AsientoId&&a.Anulado)?0:f.Total)
                - (db.NotasCreditoCompra.Where(n => n.EmpresaId == empresa && n.FacturaId == f.Id && (corte == null || n.Fecha <= corte)).Sum(n => (decimal?)n.Total) ?? 0)
                - (db.PagosProveedor.Where(p => p.EmpresaId == empresa && p.FacturaId == f.Id && (corte == null || p.Fecha <= corte) && !db.ReversionesPagoProveedor.Any(r => r.PagoId == p.Id && (corte == null || r.Fecha <= corte))).Sum(p => (decimal?)p.Importe) ?? 0)
                + (db.AplicacionesSaldoProveedor.Where(a => a.EmpresaId == empresa && a.FacturaOrigenId == f.Id && (corte == null || a.Fecha <= corte)).Sum(a => (decimal?)a.Importe) ?? 0)
                - (db.AplicacionesSaldoProveedor.Where(a => a.EmpresaId == empresa && a.FacturaDestinoId == f.Id && (corte == null || a.Fecha <= corte)).Sum(a => (decimal?)a.Importe) ?? 0)
                - (anticipos.Where(a => a.FacturaId == f.Id).Sum(a => (decimal?)a.Importe) ?? 0),
            // Los traslados existentes no almacenan valor GTQ. Para USD se bloquean
            // nuevas liquidaciones de esas facturas hasta definir su valoración.
            PendienteGtq = (db.AsientosContables.Any(a=>a.Id==f.AsientoId&&a.Anulado)?0:f.TotalGtq)
                - (db.NotasCreditoCompra.Where(n => n.EmpresaId == empresa && n.FacturaId == f.Id && (corte == null || n.Fecha <= corte)).Sum(n => (decimal?)n.TotalGtq) ?? 0)
                - (db.PagosProveedor.Where(p => p.EmpresaId == empresa && p.FacturaId == f.Id && (corte == null || p.Fecha <= corte) && !db.ReversionesPagoProveedor.Any(r => r.PagoId == p.Id && (corte == null || r.Fecha <= corte))).Sum(p => (decimal?)p.DeudaCanceladaGtq) ?? 0)
                - (anticipos.Where(a => a.FacturaId == f.Id).Sum(a => (decimal?)a.DeudaCanceladaGtq) ?? 0)
        });
    }

    public static async Task ValidarFecha(ApplicationDbContext db, Guid empresa, Guid factura, DateOnly fecha, CancellationToken ct)
    {
        if (await db.PagosProveedor.AnyAsync(p => p.EmpresaId == empresa && p.FacturaId == factura && p.Fecha > fecha, ct) ||
            await db.NotasCreditoCompra.AnyAsync(n => n.EmpresaId == empresa && n.FacturaId == factura && n.Fecha > fecha, ct) ||
            await db.AplicacionesSaldoProveedor.AnyAsync(a => a.EmpresaId == empresa && (a.FacturaOrigenId == factura || a.FacturaDestinoId == factura) && a.Fecha > fecha, ct) ||
            await db.AplicacionesAnticipoProveedor.AnyAsync(a => a.EmpresaId == empresa && a.FacturaId == factura && a.Fecha > fecha, ct) ||
            await (from r in db.ReversionesPagoProveedor join p in db.PagosProveedor on r.PagoId equals p.Id where r.EmpresaId == empresa && p.FacturaId == factura && r.Fecha > fecha select r.Id).AnyAsync(ct) ||
            await (from r in db.ReversionesAnticipoProveedor join a in db.AplicacionesAnticipoProveedor on r.AplicacionId equals a.Id where r.EmpresaId == empresa && a.FacturaId == factura && r.Fecha > fecha select r.Id).AnyAsync(ct))
            throw new ArgumentException("La fecha no puede preceder a operaciones registradas de esta factura.");
    }

    public static async Task ValidarValoracionUsd(ApplicationDbContext db, Guid empresa, FacturaCompra f, CancellationToken ct)
    {
        if (f.Moneda == "USD" && await db.AplicacionesSaldoProveedor.AnyAsync(a => a.EmpresaId == empresa && (a.FacturaOrigenId == f.Id || a.FacturaDestinoId == f.Id), ct))
            throw new InvalidOperationException("Esta factura USD tiene traslados de saldos sin valoración GTQ. Requiere conciliación antes de aplicar anticipos o pagos.");
    }
}
