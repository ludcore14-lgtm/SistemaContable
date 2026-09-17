using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<CuentaContable> CuentasContables => Set<CuentaContable>();
    public DbSet<PeriodoContable> PeriodosContables => Set<PeriodoContable>();
    public DbSet<AsientoContable> AsientosContables => Set<AsientoContable>();
    public DbSet<DetalleAsiento> DetallesAsiento => Set<DetalleAsiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Empresa>(entity =>
        {
            entity.ToTable("Empresas");
            entity.HasKey(empresa => empresa.Id);

            entity.Property(empresa => empresa.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(empresa => empresa.Nit)
                .HasMaxLength(25);

            entity.HasIndex(empresa => empresa.Nit)
                .IsUnique()
                .HasFilter("[Nit] IS NOT NULL");

            entity.Property(empresa => empresa.Activa)
                .HasDefaultValue(true);
        });

        modelBuilder.Entity<CuentaContable>(entity =>
        {
            entity.ToTable("CuentasContables");
            entity.HasKey(cuenta => cuenta.Id);

            entity.Property(cuenta => cuenta.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(cuenta => cuenta.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(cuenta => cuenta.Tipo)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(cuenta => cuenta.Activa)
                .HasDefaultValue(true);

            entity.HasIndex(cuenta => new { cuenta.EmpresaId, cuenta.Codigo })
                .IsUnique();

            entity.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(cuenta => cuenta.EmpresaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<CuentaContable>()
                .WithMany()
                .HasForeignKey(cuenta => cuenta.CuentaPadreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PeriodoContable>(entity =>
        {
            entity.ToTable("PeriodosContables");

            entity.HasKey(periodo => periodo.Id);

            entity.Property(periodo => periodo.FechaInicio)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(periodo => periodo.FechaFin)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(periodo => periodo.Cerrado)
                .HasDefaultValue(false);

            entity.HasIndex(periodo => new
                    {
                        periodo.EmpresaId,
                        periodo.Anio,
                        periodo.Mes
                    })
                .IsUnique();

            entity.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(periodo => periodo.EmpresaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AsientoContable>(entity =>
        {
            entity.ToTable("AsientosContables");

            entity.HasKey(asiento => asiento.Id);

            entity.Property(asiento => asiento.Fecha)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(asiento => asiento.Concepto)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(asiento => asiento.TipoDocumento)
                .HasMaxLength(50);

            entity.Property(asiento => asiento.DocumentoReferencia)
                .HasMaxLength(100);

            entity.Property(asiento => asiento.CreatedBy)
                .HasMaxLength(100);

            entity.Property(asiento => asiento.Anulado)
                .HasDefaultValue(false);

            entity.Property(asiento => asiento.FechaAnulacionUtc);

            entity.Property(asiento => asiento.AnuladoPor)
                .HasMaxLength(100);

            entity.Property(asiento => asiento.MotivoAnulacion)
                .HasMaxLength(500);    

            entity.HasIndex(asiento => new
                    {
                        asiento.EmpresaId,
                        asiento.Numero
                    })
                .IsUnique();

            entity.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(asiento => asiento.EmpresaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<PeriodoContable>()
                .WithMany()
                .HasForeignKey(asiento => asiento.PeriodoContableId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DetalleAsiento>(entity =>
        {
            entity.ToTable("DetallesAsiento");

            entity.HasKey(detalle => detalle.Id);

            entity.Property(detalle => detalle.Descripcion)
                .HasMaxLength(300);

            entity.Property(detalle => detalle.Debe)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(detalle => detalle.Haber)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.HasOne<AsientoContable>()
                .WithMany()
                .HasForeignKey(detalle => detalle.AsientoContableId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<CuentaContable>()
                .WithMany()
                .HasForeignKey(detalle => detalle.CuentaContableId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges()
    {
        SetAuditDates();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetAuditDates();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void SetAuditDates()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(entity => entity.CreatedAtUtc).CurrentValue = now;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAtUtc).IsModified = false;
                entry.Property(entity => entity.UpdatedAtUtc).CurrentValue = now;
            }
        }
    }
}
