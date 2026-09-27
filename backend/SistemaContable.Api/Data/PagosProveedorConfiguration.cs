using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class PagosProveedorConfiguration {
 public static void ConfigurarPagosProveedor(this ModelBuilder b){b.Entity<PagoProveedor>(e=>{
 e.ToTable("PagosProveedor");e.HasKey(x=>x.Id);
 e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.HasIndex(x=>x.AsientoId).IsUnique();
 e.HasIndex(x=>new{x.EmpresaId,x.CuentaSalidaId,x.Referencia}).IsUnique();
 e.Property(x=>x.Referencia).HasMaxLength(100);e.Property(x=>x.Metodo).HasMaxLength(20);e.Property(x=>x.Moneda).HasMaxLength(3);e.Property(x=>x.Usuario).HasMaxLength(100);e.Property(x=>x.HuellaSolicitud).HasMaxLength(64);
 e.Property(x=>x.TipoCambio).HasPrecision(18,6);
 foreach(var n in new[]{"Importe","SalidaGtq","DeudaCanceladaGtq","DiferenciaGtq"})e.Property<decimal>(n).HasPrecision(18,2);
 e.HasOne<FacturaCompra>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.FacturaId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<CuentaContable>().WithMany().HasForeignKey(x=>x.CuentaSalidaId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<CuentaContable>().WithMany().HasForeignKey(x=>x.CuentaDiferenciaId).OnDelete(DeleteBehavior.Restrict);
 });}
}
