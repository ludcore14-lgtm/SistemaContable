using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;

public static class CorreccionCostoConfiguration
{
    public static void ConfigurarCorreccionesCosto(this ModelBuilder b)
    {
        b.Entity<CorreccionCostoInventario>(e => {
            e.ToTable("CorreccionesCostosInventario", t => t.HasCheckConstraint("CK_CorreccionCosto_Valores", "[CantidadEntrada] > 0 AND [CantidadValorada] > 0 AND [CostoNuevo] >= 0 AND [ValorNuevo] >= 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Numero).UseIdentityColumn();
            e.HasIndex(x => new { x.EmpresaId, x.SolicitudId }).IsUnique();
            e.HasIndex(x => new { x.MovimientoId, x.Numero });
            e.Property(x => x.CantidadEntrada).HasPrecision(28,4);
            e.Property(x => x.CantidadValorada).HasPrecision(28,4);
            foreach (var nombre in new[] { "CostoAnterior", "CostoNuevo", "ValorEntradaAnterior", "ValorEntradaNuevo", "Diferencia", "ValorAnterior", "ValorNuevo", "PromedioAnterior", "PromedioNuevo" })
                e.Property<decimal>(nombre).HasPrecision(28,8);
            e.Property(x => x.CostoDocumento).HasPrecision(18,4);
            e.Property(x => x.TipoCambio).HasPrecision(18,6);
            e.Property(x => x.MonedaDocumento).HasMaxLength(3);
            e.Property(x => x.Motivo).HasMaxLength(300);
            e.Property(x => x.Referencia).HasMaxLength(100);
            e.Property(x => x.UsuarioNombre).HasMaxLength(200);
            e.HasOne<MovimientoInventario>().WithMany().HasForeignKey(x => x.MovimientoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ValoracionInventario>().WithMany().HasForeignKey(x => x.ValoracionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CorreccionCostoInventario>().WithMany().HasForeignKey(x => x.CorreccionAnteriorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
