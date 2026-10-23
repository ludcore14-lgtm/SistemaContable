using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class EntregasVentaConfiguration {
 public static void ConfigurarEntregasVenta(this ModelBuilder model){
 model.Entity<EntregaVenta>(e=>{
 e.ToTable("EntregasVenta");e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.EmpresaId,x.Id});
 e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<DocumentoVenta>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.OrdenId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<Bodega>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.BodegaId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<Usuario>().WithMany().HasForeignKey(x=>x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
 e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.OrdenNumero).HasMaxLength(30);e.Property(x=>x.BodegaNombre).HasMaxLength(240);e.Property(x=>x.Usuario).HasMaxLength(50);e.Property(x=>x.Observaciones).HasMaxLength(500);
 e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.Numero}).IsUnique();
 });
 model.Entity<LineaEntregaVenta>(e=>{
 e.ToTable("LineasEntregaVenta");e.HasKey(x=>x.Id);e.Property(x=>x.Cantidad).HasPrecision(18,4);
 e.HasOne<EntregaVenta>().WithMany().HasForeignKey(x=>x.EntregaId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<MovimientoInventario>().WithMany().HasForeignKey(x=>x.MovimientoId).OnDelete(DeleteBehavior.Restrict);
 e.HasIndex(x=>new{x.EntregaId,x.LineaOrden}).IsUnique();e.HasIndex(x=>x.MovimientoId).IsUnique();
 });
 }
}
