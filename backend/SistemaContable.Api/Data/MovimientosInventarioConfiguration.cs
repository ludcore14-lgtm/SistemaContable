using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Data;

public static class MovimientosInventarioConfiguration
{
    public static void ConfigurarMovimientos(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ExistenciaInventario>(e =>
        {
            e.ToTable("ExistenciasInventario", t => t.HasCheckConstraint("CK_Existencias_NoNegativas", "[Cantidad] >= 0"));
            e.HasKey(x => new { x.EmpresaId, x.ArticuloId, x.BodegaId });
            e.Property(x => x.Cantidad).HasPrecision(18, 4);
            e.HasOne<Articulo>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.ArticuloId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Bodega>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.BodegaId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MovimientoInventario>(e =>
        {
            e.ToTable("MovimientosInventario", t =>
            {
                t.HasCheckConstraint("CK_Movimientos_Cantidad", "[Cantidad] > 0");
                t.HasCheckConstraint("CK_Movimientos_Bodegas", "([Tipo] = 'Entrada' AND [BodegaOrigenId] IS NULL AND [BodegaDestinoId] IS NOT NULL) OR ([Tipo] = 'Salida' AND [BodegaOrigenId] IS NOT NULL AND [BodegaDestinoId] IS NULL) OR ([Tipo] = 'Traslado' AND [BodegaOrigenId] IS NOT NULL AND [BodegaDestinoId] IS NOT NULL AND [BodegaOrigenId] <> [BodegaDestinoId])");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Numero).UseIdentityColumn();
            e.HasIndex(x => x.Numero).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.ArticuloId, x.Numero });
            e.Property(x => x.Tipo).HasMaxLength(10);
            e.Property(x => x.EsAjuste).HasDefaultValue(false);
            e.Property(x => x.Cantidad).HasPrecision(18, 4);
            e.Property(x => x.SaldoOrigen).HasPrecision(18, 4);
            e.Property(x => x.SaldoDestino).HasPrecision(18, 4);
            e.Property(x => x.Motivo).HasMaxLength(300);
            e.Property(x => x.Referencia).HasMaxLength(100);
            e.Property(x => x.UsuarioNombre).HasMaxLength(200);
            e.HasOne<Articulo>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.ArticuloId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Bodega>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.BodegaOrigenId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Bodega>().WithMany().HasForeignKey(x => new { x.EmpresaId, x.BodegaDestinoId }).HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
