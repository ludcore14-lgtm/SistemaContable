using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class FacturasCompraConfiguration
{
 public static void ConfigurarFacturasCompra(this ModelBuilder b) {
 b.Entity<FacturaCompra>(e=>{
 e.ToTable("FacturasCompra");e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.EmpresaId,x.Id});
 e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.ProveedorId,x.Referencia}).IsUnique();e.HasIndex(x=>x.AsientoId).IsUnique();
 e.Property(x=>x.Referencia).HasMaxLength(100);e.Property(x=>x.Usuario).HasMaxLength(100);e.Property(x=>x.ProveedorNombre).HasMaxLength(200);e.Property(x=>x.ProveedorIdentificacion).HasMaxLength(40);
 e.Property(x=>x.Moneda).HasMaxLength(3);e.Property(x=>x.Tratamiento).HasMaxLength(30);e.Property(x=>x.MotivoFiscal).HasMaxLength(300);e.Property(x=>x.HuellaSolicitud).HasMaxLength(64);
 e.Property(x=>x.AutorizacionFel).HasMaxLength(36);e.Property(x=>x.SerieFel).HasMaxLength(20);e.Property(x=>x.NumeroFel).HasMaxLength(20);e.Property(x=>x.TipoDte).HasMaxLength(4);
 e.HasIndex(x=>new{x.EmpresaId,x.AutorizacionFel}).IsUnique().HasFilter("[AutorizacionFel] IS NOT NULL");
 e.HasIndex(x=>new{x.EmpresaId,x.ProveedorId,x.SerieFel,x.NumeroFel}).IsUnique().HasFilter("[SerieFel] IS NOT NULL AND [NumeroFel] IS NOT NULL");
 e.Property(x=>x.TipoCambio).HasPrecision(18,6);
 foreach(var n in new[]{"Neto","Iva","Total","NetoGtq","IvaGtq","TotalGtq"})e.Property<decimal>(n).HasPrecision(18,2);
 e.HasOne<Proveedor>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.ProveedorId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<CuentaContable>().WithMany().HasForeignKey(x=>x.CuentaProveedorId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<CuentaContable>().WithMany().HasForeignKey(x=>x.CuentaIvaId).OnDelete(DeleteBehavior.Restrict);
 });
 b.Entity<LineaFacturaCompra>(e=>{
 e.ToTable("LineasFacturaCompra");e.HasKey(x=>x.Id);e.HasIndex(x=>x.MovimientoId).IsUnique();
 e.Property(x=>x.Articulo).HasMaxLength(250);e.Property(x=>x.Cantidad).HasPrecision(18,4);e.Property(x=>x.Costo).HasPrecision(18,4);e.Property(x=>x.Neto).HasPrecision(18,2);e.Property(x=>x.ImportePendienteGtq).HasPrecision(18,2);
 e.HasOne<FacturaCompra>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.FacturaId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<MovimientoInventario>().WithMany().HasForeignKey(x=>x.MovimientoId).OnDelete(DeleteBehavior.Restrict);
 });
 }
}
