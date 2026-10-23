using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Data;

public static class AplicacionesSaldoProveedorConfiguration
{
    public static void ConfigurarAplicacionesSaldoProveedor(this ModelBuilder b)
    {
        b.Entity<AplicacionSaldoProveedor>(e =>
        {
            e.ToTable("AplicacionesSaldoProveedor");

            e.HasKey(x => x.Id);

            // Idempotencia: una misma solicitud no puede procesarse
            // dos veces dentro de la misma empresa.
            e.HasIndex(x => new
            {
                x.EmpresaId,
                x.SolicitudId
            }).IsUnique();

            // Facilita consultar las aplicaciones realizadas desde
            // una nota de crédito/origen determinado.
            e.HasIndex(x => new
            {
                x.EmpresaId,
                x.NotaCreditoId
            });

            // Facilita calcular cuánto crédito salió de una factura origen.
            e.HasIndex(x => new
            {
                x.EmpresaId,
                x.FacturaOrigenId
            });

            // Facilita calcular cuánto saldo fue aplicado a una factura destino.
            e.HasIndex(x => new
            {
                x.EmpresaId,
                x.FacturaDestinoId
            });

            e.Property(x => x.Fecha)
                .HasColumnType("date")
                .IsRequired();

            e.Property(x => x.Moneda)
                .HasMaxLength(3)
                .IsRequired();

            e.Property(x => x.Importe)
                .HasPrecision(18, 2)
                .IsRequired();

            e.Property(x => x.Usuario)
                .HasMaxLength(100);

            e.Property(x => x.HuellaSolicitud)
                .HasMaxLength(64);

            e.HasOne<Proveedor>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.EmpresaId,
                    x.ProveedorId
                })
                .HasPrincipalKey(x => new
                {
                    x.EmpresaId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<NotaCreditoCompra>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.EmpresaId,
                    x.NotaCreditoId
                })
                .HasPrincipalKey(x => new
                {
                    x.EmpresaId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<FacturaCompra>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.EmpresaId,
                    x.FacturaOrigenId
                })
                .HasPrincipalKey(x => new
                {
                    x.EmpresaId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<FacturaCompra>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.EmpresaId,
                    x.FacturaDestinoId
                })
                .HasPrincipalKey(x => new
                {
                    x.EmpresaId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}