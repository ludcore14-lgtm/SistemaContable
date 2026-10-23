using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class PreparacionesFacturaVentaConfiguration {
 public static void ConfigurarPreparacionesFacturaVenta(this ModelBuilder model)=>model.Entity<PreparacionFacturaVenta>(e=>{
 e.ToTable("PreparacionesFacturaVenta");e.HasKey(x=>x.Id);
 e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<EntregaVenta>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.EntregaId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.Property(x=>x.Modalidad).HasMaxLength(30).HasDefaultValue("DesdeEntrega");e.Property(x=>x.BodegaNombre).HasMaxLength(240).HasDefaultValue("");e.Property(x=>x.MovimientosJson).HasDefaultValue("[]");
 e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.EntregaNumero).HasMaxLength(30);e.Property(x=>x.OrdenNumero).HasMaxLength(30);e.Property(x=>x.Estado).HasMaxLength(30);e.Property(x=>x.HuellaSolicitud).HasMaxLength(64);
 e.Property(x=>x.Total).HasPrecision(18,2);e.Property(x=>x.Version).IsConcurrencyToken();
 e.HasIndex(x=>new{x.EmpresaId,x.Numero}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();
 e.HasIndex(x=>new{x.EmpresaId,x.EntregaId}).IsUnique().HasFilter("[EntregaId] IS NOT NULL AND [Estado] <> 'Anulada'");
 });
}
