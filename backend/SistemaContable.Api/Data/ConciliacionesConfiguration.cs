using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;

public static class ConciliacionesConfiguration
{
    public static void ConfigurarConciliaciones(this ModelBuilder b)
    {
        b.Entity<CuentaBancaria>(e => {
            e.ToTable("CuentasBancarias", t => t.HasCheckConstraint("CK_CuentaBancaria_Moneda", "[Moneda] = 'GTQ'"));
            e.HasKey(x => x.Id); e.HasAlternateKey(x => new { x.EmpresaId, x.Id });
            e.HasIndex(x => new { x.EmpresaId, x.CuentaContableId }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.Property(x => x.Banco).HasMaxLength(100); e.Property(x => x.Alias).HasMaxLength(100);
            e.Property(x => x.Moneda).HasMaxLength(3); e.Property(x => x.Usuario).HasMaxLength(100); e.Property(x => x.HuellaSolicitud).HasMaxLength(64);
            e.HasOne<CuentaContable>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.CuentaContableId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ConciliacionBancaria>(e => {
            e.ToTable("ConciliacionesBancarias", t => { t.HasCheckConstraint("CK_Conciliacion_Fechas", "[Desde] <= [Hasta] AND [Version] > 0"); t.HasCheckConstraint("CK_Conciliacion_Documento", "ISJSON([DocumentoJson]) = 1"); });
            e.HasKey(x => x.Id); e.HasAlternateKey(x => new { x.EmpresaId, x.Id });
            e.HasIndex(x => x.CuentaBancariaId).IsUnique().HasFilter("[Cerrada] = 0 AND [Descartada] = 0");
            e.HasIndex(x => new { x.CuentaBancariaId, x.Desde, x.Hasta }).IsUnique().HasFilter("[Descartada] = 0");
            e.Property(x => x.Version).IsConcurrencyToken(); e.Property(x => x.SaldoInicial).HasPrecision(18,2); e.Property(x => x.SaldoFinal).HasPrecision(18,2);
            e.Property(x => x.Usuario).HasMaxLength(100); e.Property(x => x.HuellaLibroCierre).HasMaxLength(64);
            e.HasOne<CuentaBancaria>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.CuentaBancariaId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<EventoConciliacion>(e => {
            e.ToTable("EventosConciliacion"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.HasIndex(x => new { x.ConciliacionId, x.Version }).IsUnique();
            e.Property(x => x.Accion).HasMaxLength(20); e.Property(x => x.Motivo).HasMaxLength(300); e.Property(x => x.Usuario).HasMaxLength(100); e.Property(x => x.HuellaSolicitud).HasMaxLength(64);
            e.HasOne<ConciliacionBancaria>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.ConciliacionId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ReservaConciliacion>(e => {
            e.ToTable("ReservasConciliacion"); e.HasKey(x => x.Id); e.HasIndex(x => x.DetalleAsientoId).IsUnique();
            e.HasOne<ConciliacionBancaria>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.ConciliacionId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DetalleAsiento>().WithMany().HasForeignKey(x => x.DetalleAsientoId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
