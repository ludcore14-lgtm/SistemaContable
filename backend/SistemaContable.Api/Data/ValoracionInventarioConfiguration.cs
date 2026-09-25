using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class ValoracionInventarioConfiguration
{
    public static void ConfigurarValoracion(this ModelBuilder b)
    {
        b.Entity<ValoracionInventario>(e => {
            e.ToTable("ValoracionesInventario", t => t.HasCheckConstraint("CK_Valoracion_Saldos", "[CantidadValorada] >= 0 AND [ValorTotal] >= 0 AND [CostoApertura] >= 0"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EmpresaId, x.ArticuloId }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.Property(x => x.Moneda).HasMaxLength(3);
            e.Property(x => x.CantidadApertura).HasPrecision(28,4);
            e.Property(x => x.CantidadValorada).HasPrecision(28,4);
            e.Property(x => x.MonedaDocumento).HasMaxLength(3);
            e.Property(x => x.CostoDocumento).HasPrecision(18,6);
            e.Property(x => x.TipoCambio).HasPrecision(18,6);
            e.Property(x => x.CostoApertura).HasPrecision(18,6);
            e.Property(x => x.ValorTotal).HasPrecision(28,8);
            e.Property(x => x.Motivo).HasMaxLength(300);
            e.Property(x => x.Referencia).HasMaxLength(100);
            e.Property(x => x.UsuarioNombre).HasMaxLength(200);
            e.HasOne<Articulo>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.ArticuloId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<CostoMovimientoInventario>(e => {
            e.ToTable("CostosMovimientosInventario"); e.HasKey(x => x.MovimientoId);
            e.HasOne<MovimientoInventario>().WithOne().HasForeignKey<CostoMovimientoInventario>(x => x.MovimientoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ValoracionInventario>().WithMany().HasForeignKey(x => x.ValoracionId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.MonedaDocumento).HasMaxLength(3);
            e.Property(x => x.CostoDocumento).HasPrecision(18,6);
            e.Property(x => x.TipoCambio).HasPrecision(18,6);
            e.Property(x => x.CostoEntrada).HasPrecision(18,6);
            e.Property(x => x.CostoAplicado).HasPrecision(28,8);
            e.Property(x => x.ValorMovimiento).HasPrecision(28,8);
            e.Property(x => x.CantidadFinal).HasPrecision(28,4);
            e.Property(x => x.ValorFinal).HasPrecision(28,8);
        });
    }
}
