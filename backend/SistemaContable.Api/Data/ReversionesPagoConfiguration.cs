using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class ReversionesPagoConfiguration {
 public static void ConfigurarReversionesPago(this ModelBuilder b){
 b.Entity<PagoProveedor>().HasAlternateKey(x=>new{x.EmpresaId,x.Id});
 b.Entity<ReversionPagoProveedor>(e=>{
 e.ToTable("ReversionesPagoProveedor");e.HasKey(x=>x.Id);e.HasIndex(x=>x.PagoId).IsUnique();e.HasIndex(x=>x.AsientoId).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();
 e.Property(x=>x.Motivo).HasMaxLength(300);e.Property(x=>x.Usuario).HasMaxLength(100);e.Property(x=>x.HuellaSolicitud).HasMaxLength(64);
 e.HasOne<PagoProveedor>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.PagoId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);
 });}
}
