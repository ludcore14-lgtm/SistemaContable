using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class NotasCreditoConfiguration {
 public static void ConfigurarNotasCredito(this ModelBuilder b){
 b.Entity<NotaCreditoCompra>(e=>{e.ToTable("NotasCreditoCompra");e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.ProveedorId,x.Serie,x.Numero}).IsUnique();e.HasIndex(x=>x.AsientoId).IsUnique();
 e.Property(x=>x.Tratamiento).HasMaxLength(20).HasDefaultValue("Devolucion");e.HasOne<CuentaContable>().WithMany().HasForeignKey(x=>x.CuentaBonificacionId).OnDelete(DeleteBehavior.Restrict);e.Property(x=>x.Serie).HasMaxLength(20);e.Property(x=>x.Numero).HasMaxLength(20);e.Property(x=>x.Motivo).HasMaxLength(300);e.Property(x=>x.Usuario).HasMaxLength(100);e.Property(x=>x.HuellaSolicitud).HasMaxLength(64);
 foreach(var n in new[]{"Neto","Iva","Total","NetoGtq","IvaGtq","TotalGtq"})e.Property<decimal>(n).HasPrecision(18,2);
 e.HasOne<FacturaCompra>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.FacturaId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<Proveedor>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.ProveedorId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);});
 b.Entity<LineaNotaCreditoCompra>(e=>{e.ToTable("LineasNotaCreditoCompra");e.HasKey(x=>x.Id);e.Property(x=>x.Cantidad).HasPrecision(18,4);e.Property(x=>x.Neto).HasPrecision(18,2);e.Property(x=>x.ReduccionInventarioGtq).HasPrecision(18,2);e.Property(x=>x.ValorAnterior).HasPrecision(28,8);e.Property(x=>x.ValorNuevo).HasPrecision(28,8);e.Property(x=>x.CantidadValorada).HasPrecision(18,4);e.HasIndex(x=>x.MovimientoId).IsUnique();e.HasIndex(x=>new{x.NotaId,x.LineaFacturaId}).IsUnique();e.HasOne<NotaCreditoCompra>().WithMany().HasForeignKey(x=>x.NotaId).OnDelete(DeleteBehavior.Restrict);e.HasOne<LineaFacturaCompra>().WithMany().HasForeignKey(x=>x.LineaFacturaId).OnDelete(DeleteBehavior.Restrict);e.HasOne<MovimientoInventario>().WithMany().HasForeignKey(x=>x.MovimientoId).OnDelete(DeleteBehavior.Restrict);});
 }
}
