using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class DocumentosVentaConfiguration
{
 public static void ConfigurarDocumentosVenta(this ModelBuilder model) => model.Entity<DocumentoVenta>(e => {
 e.ToTable("DocumentosVenta"); e.HasKey(x=>x.Id);e.HasAlternateKey(x=>new{x.EmpresaId,x.Id});
 e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<Cliente>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.ClienteId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.HasOne<DocumentoVenta>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.CotizacionOrigenId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
 e.Property(x=>x.Tipo).HasMaxLength(20);e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.Estado).HasMaxLength(20);e.Property(x=>x.CotizacionOrigenNumero).HasMaxLength(30);
 e.Property(x=>x.DatosJson).HasColumnType("nvarchar(max)");e.Property(x=>x.AuditoriaJson).HasColumnType("nvarchar(max)");
 e.Property(x=>x.Total).HasPrecision(18,2);e.Property(x=>x.Version).IsConcurrencyToken();
 e.HasIndex(x=>new{x.EmpresaId,x.Numero}).IsUnique();
 e.HasIndex(x=>new{x.EmpresaId,x.CotizacionOrigenId}).IsUnique().HasFilter("[CotizacionOrigenId] IS NOT NULL");
 });
}
