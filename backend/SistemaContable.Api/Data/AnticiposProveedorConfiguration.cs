using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Data;

public static class AnticiposProveedorConfiguration
{
    public static void ConfigurarAnticiposProveedor(this ModelBuilder b)
    {
        b.Entity<AnticipoProveedor>(e =>
        {
            e.ToTable("AnticiposProveedor", t => t.HasCheckConstraint("CK_Anticipo_Importe", "[Importe] > 0 AND [ImporteGtq] > 0 AND [TipoCambio] > 0 AND [Moneda] IN ('GTQ','USD') AND ([Moneda] <> 'GTQ' OR [TipoCambio] = 1)"));
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.EmpresaId, x.Id });
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.CuentaSalidaId, x.Referencia }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.ProveedorId, x.Moneda, x.Fecha });
            e.HasIndex(x => x.AsientoId).IsUnique();
            e.Property(x => x.Moneda).HasMaxLength(3);
            e.Property(x => x.Metodo).HasMaxLength(20);
            e.Property(x => x.Referencia).HasMaxLength(100);
            e.Property(x => x.Usuario).HasMaxLength(100);
            e.Property(x => x.HuellaSolicitud).HasMaxLength(64);
            e.Property(x => x.Importe).HasPrecision(18, 2);
            e.Property(x => x.ImporteGtq).HasPrecision(18, 2);
            e.Property(x => x.TipoCambio).HasPrecision(18, 6);
            e.HasOne<Proveedor>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.ProveedorId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CuentaContable>().WithMany().HasForeignKey(x => x.CuentaAnticipoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CuentaContable>().WithMany().HasForeignKey(x => x.CuentaSalidaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AsientoContable>().WithMany().HasForeignKey(x => x.AsientoId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<AplicacionAnticipoProveedor>(e =>
        {
            e.ToTable("AplicacionesAnticipoProveedor", t => t.HasCheckConstraint("CK_AplicacionAnticipo_Importe", "[Importe] > 0 AND [AnticipoConsumidoGtq] >= 0 AND [DeudaCanceladaGtq] >= 0"));
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.EmpresaId, x.Id });
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.HasIndex(x => x.AsientoId).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.FacturaId, x.Fecha });
            e.Property(x => x.Usuario).HasMaxLength(100);
            e.Property(x => x.HuellaSolicitud).HasMaxLength(64);
            foreach (var n in new[] { "Importe", "AnticipoConsumidoGtq", "DeudaCanceladaGtq", "DiferenciaGtq" }) e.Property<decimal>(n).HasPrecision(18, 2);
            e.HasOne<AnticipoProveedor>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.AnticipoId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<FacturaCompra>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.FacturaId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AsientoContable>().WithMany().HasForeignKey(x => x.AsientoId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ReversionAnticipoProveedor>(e =>
        {
            e.ToTable("ReversionesAnticipoProveedor", t => t.HasCheckConstraint("CK_ReversionAnticipo_Destino", "([AnticipoId] IS NOT NULL AND [AplicacionId] IS NULL) OR ([AnticipoId] IS NULL AND [AplicacionId] IS NOT NULL)"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.HasIndex(x => x.AsientoId).IsUnique();
            e.HasIndex(x => x.AnticipoId).IsUnique().HasFilter("[AnticipoId] IS NOT NULL");
            e.HasIndex(x => x.AplicacionId).IsUnique().HasFilter("[AplicacionId] IS NOT NULL");
            e.Property(x => x.Motivo).HasMaxLength(300);
            e.Property(x => x.Usuario).HasMaxLength(100);
            e.Property(x => x.HuellaSolicitud).HasMaxLength(64);
            e.HasOne<AnticipoProveedor>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.AnticipoId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AplicacionAnticipoProveedor>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.AplicacionId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AsientoContable>().WithMany().HasForeignKey(x => x.AsientoId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
