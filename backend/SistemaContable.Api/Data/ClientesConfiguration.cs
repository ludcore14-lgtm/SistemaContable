using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class ClientesConfiguration
{
 public static void ConfigurarClientes(this ModelBuilder model) => model.Entity<Cliente>(e => {
 e.ToTable("Clientes"); e.HasKey(x=>x.Id); e.HasAlternateKey(x=>new{x.EmpresaId,x.Id});
 e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
 e.HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();

 e.Property(x=>x.Codigo).HasMaxLength(30);e.Property(x=>x.Nombre).HasMaxLength(200);
 e.Property(x=>x.Identificacion).HasMaxLength(40);e.Property(x=>x.MonedaPreferida).HasMaxLength(3);
 e.Property(x=>x.Correo).HasMaxLength(200);e.Property(x=>x.Telefono).HasMaxLength(40);e.Property(x=>x.Direccion).HasMaxLength(400);
 e.Property(x=>x.CreadoPor).HasMaxLength(100);e.Property(x=>x.ActualizadoPor).HasMaxLength(100);
 e.Property<string>("NombreUnico").HasMaxLength(200).HasComputedColumnSql("REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(UPPER(LTRIM(RTRIM([Nombre]))), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' ') COLLATE Latin1_General_100_CI_AS",stored:true);

 e.Property<string>("IdentificacionUnica").HasMaxLength(40).HasComputedColumnSql("NULLIF(NULLIF(UPPER(REPLACE(REPLACE(REPLACE([Identificacion], '-', ''), ' ', ''), CHAR(9), '')), 'CF'), '') COLLATE Latin1_General_100_CI_AS",stored:true);
 e.HasIndex("EmpresaId","IdentificacionUnica").IsUnique().HasFilter("[Identificacion] IS NOT NULL AND [Identificacion] <> 'CF'");
 e.Property(x=>x.DireccionEntrega).HasMaxLength(400);
 e.Property(x=>x.CondicionPago).HasMaxLength(10); e.Property(x=>x.LimiteCredito).HasPrecision(18,2);
 e.ToTable(t=>t.HasCheckConstraint("CK_Clientes_Credito", "[CondicionPago] IN ('Contado','Credito') AND [DiasCredito] BETWEEN 0 AND 365 AND [LimiteCredito] >= 0 AND ([CondicionPago] = 'Credito' OR ([DiasCredito] = 0 AND [LimiteCredito] = 0))"));
 e.Property(x=>x.TipoCliente).HasMaxLength(20);
 e.Property(x=>x.PrimerNombre).HasMaxLength(50);e.Property(x=>x.SegundoNombre).HasMaxLength(50);
 e.Property(x=>x.PrimerApellido).HasMaxLength(50);e.Property(x=>x.SegundoApellido).HasMaxLength(50);
 e.Property(x=>x.TipoIdentificacion).HasMaxLength(15);e.Property(x=>x.NumeroIdentificacion).HasMaxLength(40);
 e.HasIndex(x=>new{x.EmpresaId,x.TipoIdentificacion,x.NumeroIdentificacion}).IsUnique().HasFilter("[NumeroIdentificacion] IS NOT NULL");
 e.Property(x=>x.Version).IsConcurrencyToken();
 });
}

