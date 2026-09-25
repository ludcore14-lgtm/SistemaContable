using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class ProveedoresConfiguration
{
 public static void ConfigurarProveedores(this ModelBuilder model) => model.Entity<Proveedor>(e => {
 e.ToTable("Proveedores"); e.HasKey(x=>x.Id); e.HasAlternateKey(x=>new{x.EmpresaId,x.Id});
 e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
 e.HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();
 e.HasIndex(x=>new{x.EmpresaId,x.Identificacion}).IsUnique().HasFilter("[Identificacion] IS NOT NULL");
 e.Property(x=>x.Codigo).HasMaxLength(30);e.Property(x=>x.Nombre).HasMaxLength(200);
 e.Property(x=>x.Identificacion).HasMaxLength(40);e.Property(x=>x.MonedaPreferida).HasMaxLength(3);
 e.Property(x=>x.Correo).HasMaxLength(200);e.Property(x=>x.Telefono).HasMaxLength(40);e.Property(x=>x.Direccion).HasMaxLength(400);
 e.Property(x=>x.CreadoPor).HasMaxLength(100);e.Property(x=>x.ActualizadoPor).HasMaxLength(100);
 e.Property<string>("NombreUnico").HasMaxLength(200).HasComputedColumnSql("REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(UPPER(LTRIM(RTRIM([Nombre]))), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' ') COLLATE Latin1_General_100_CI_AS",stored:true);
 e.HasIndex("EmpresaId","NombreUnico").IsUnique().HasFilter("[Nombre] IS NOT NULL");
 e.Property<string>("IdentificacionUnica").HasMaxLength(40).HasComputedColumnSql("NULLIF(UPPER(REPLACE(REPLACE(REPLACE([Identificacion], '-', ''), ' ', ''), CHAR(9), '')), '') COLLATE Latin1_General_100_CI_AS",stored:true);
 e.HasIndex("EmpresaId","IdentificacionUnica").IsUnique().HasFilter("[Identificacion] IS NOT NULL");
 e.Property(x=>x.Version).IsConcurrencyToken();
 });
}

