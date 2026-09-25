using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class IntegracionInventarioConfiguration
{
    public static void ConfigurarIntegracionInventario(this ModelBuilder b)
    {
        b.Entity<IntegracionInventario>(e => {
            e.ToTable("IntegracionesInventario"); e.HasKey(x=>x.Id); e.HasIndex(x=>x.EmpresaId).IsUnique();
            e.Property(x=>x.Usuario).HasMaxLength(100);
            e.Property(x=>x.ValorApertura).HasPrecision(28,8); e.Property(x=>x.ValorBase).HasPrecision(28,8);
            e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            foreach(var n in new[]{"InventarioId","EntradaGtqId","EntradaUsdId","SalidaId","PositivoId","NegativoId","AperturaId"})
                e.HasOne<CuentaContable>().WithMany().HasForeignKey(n).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<AsientoInventario>(e => {
            e.ToTable("AsientosInventario"); e.HasKey(x=>x.Id);
            e.Property(x=>x.Origen).HasMaxLength(30);
            e.HasIndex(x=>new{x.EmpresaId,x.Origen,x.DocumentoId}).IsUnique();
            e.HasIndex(x=>x.AsientoId).IsUnique().HasFilter("[AsientoId] IS NOT NULL");
            e.Property(x=>x.VariacionValor).HasPrecision(28,8); e.Property(x=>x.ValorBaseFinal).HasPrecision(28,8);
            e.Property(x=>x.ImporteContable).HasPrecision(18,2);
            e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
