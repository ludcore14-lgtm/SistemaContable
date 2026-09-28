using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<NotaCreditoCompra> NotasCreditoCompra => Set<NotaCreditoCompra>();
    public DbSet<LineaNotaCreditoCompra> LineasNotaCreditoCompra => Set<LineaNotaCreditoCompra>();
    public DbSet<ReversionPagoProveedor> ReversionesPagoProveedor => Set<ReversionPagoProveedor>();
    public DbSet<PagoProveedor> PagosProveedor => Set<PagoProveedor>();
    public DbSet<FacturaCompra> FacturasCompra => Set<FacturaCompra>();
    public DbSet<LineaFacturaCompra> LineasFacturaCompra => Set<LineaFacturaCompra>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<IntegracionInventario> IntegracionesInventario => Set<IntegracionInventario>();
    public DbSet<AsientoInventario> AsientosInventario => Set<AsientoInventario>();
    public DbSet<CorreccionCostoInventario> CorreccionesCostosInventario => Set<CorreccionCostoInventario>();
    public DbSet<ValoracionInventario> ValoracionesInventario => Set<ValoracionInventario>();
    public DbSet<CostoMovimientoInventario> CostosMovimientosInventario => Set<CostoMovimientoInventario>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<ExistenciaInventario> ExistenciasInventario => Set<ExistenciaInventario>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<CuentaContable> CuentasContables => Set<CuentaContable>();
    public DbSet<PeriodoContable> PeriodosContables => Set<PeriodoContable>();
    public DbSet<AsientoContable> AsientosContables => Set<AsientoContable>();
    public DbSet<DetalleAsiento> DetallesAsiento => Set<DetalleAsiento>();
    public DbSet<Articulo> Articulos => Set<Articulo>();
    public DbSet<Bodega> Bodegas => Set<Bodega>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<ArticuloBodega> ArticulosBodegas => Set<ArticuloBodega>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioEmpresa> UsuarioEmpresas => Set<UsuarioEmpresa>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<UsuarioEmpresaRol> UsuarioEmpresaRoles => Set<UsuarioEmpresaRol>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigurarNotasCredito();
        modelBuilder.ConfigurarReversionesPago();
        modelBuilder.ConfigurarPagosProveedor();
        modelBuilder.ConfigurarFacturasCompra();
        modelBuilder.ConfigurarProveedores();
        modelBuilder.ConfigurarMovimientos();
        modelBuilder.ConfigurarValoracion();
        modelBuilder.ConfigurarCorreccionesCosto();
        modelBuilder.ConfigurarIntegracionInventario();
        ConfigurarMaestro<UnidadMedida>(modelBuilder, "UnidadesMedida");
        modelBuilder.Entity<UnidadMedida>(entity =>
        {
            entity.Property(x => x.PermiteDecimales)
                .HasDefaultValue(false);
        });
        ConfigurarMaestro<Bodega>(modelBuilder, "Bodegas");
        ConfigurarMaestro<Articulo>(modelBuilder, "Articulos");
        modelBuilder.Entity<Articulo>(entity =>
        {
            entity.Property(x => x.TipoProducto).HasMaxLength(30);
            entity.HasOne<UnidadMedida>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.UnidadMedidaId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Bodega>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.BodegaPredeterminadaId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ArticuloBodega>(entity =>
        {
            entity.ToTable("ArticulosBodegas");
            entity.HasKey(x => new { x.EmpresaId, x.ArticuloId, x.BodegaId });
            entity.HasOne<Articulo>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.ArticuloId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Bodega>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.BodegaId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });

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
            entity.Property(x => x.Moneda).HasMaxLength(3).HasDefaultValue("GTQ");
            entity.Property(x => x.TipoCambio).HasPrecision(18,6).HasDefaultValue(1m);
            entity.Property(x => x.FuenteTipoCambio).HasMaxLength(100).HasDefaultValue("Moneda base");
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
            entity.Property(x => x.DebeOriginal).HasPrecision(18,2);
            entity.Property(x => x.HaberOriginal).HasPrecision(18,2);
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


    modelBuilder.Entity<Usuario>(entity =>
{
    entity.ToTable("Usuarios");

    entity.HasKey(usuario => usuario.Id);

    entity.Property(usuario => usuario.Nombre)
        .HasMaxLength(200)
        .IsRequired();

    entity.Property(usuario => usuario.Correo).HasMaxLength(200);
    entity.Property(x => x.NombreUsuario).HasMaxLength(50).IsRequired();
    entity.HasIndex(x => x.NombreUsuario).IsUnique();
    entity.Property(x => x.Apellidos).HasMaxLength(200).IsRequired();
    entity.Property(x => x.Area).HasMaxLength(100);

    entity.Property(usuario => usuario.PasswordHash)
        .HasMaxLength(500)
        .IsRequired();

    entity.Property(usuario => usuario.Activo)
        .HasDefaultValue(true);

    entity.Property(x => x.EsSuperUsuario)
        .HasDefaultValue(false);

    entity.HasIndex(usuario => usuario.Correo)
        .IsUnique();
});

modelBuilder.Entity<UsuarioEmpresa>(entity =>
{
    entity.ToTable("UsuarioEmpresas");

    entity.HasKey(usuarioEmpresa => usuarioEmpresa.Id);

    entity.Property(usuarioEmpresa => usuarioEmpresa.Activo)
        .HasDefaultValue(true);

    entity.HasIndex(usuarioEmpresa => new
    {
        usuarioEmpresa.UsuarioId,
        usuarioEmpresa.EmpresaId
    }).IsUnique();

    entity.HasOne<Usuario>()
        .WithMany()
        .HasForeignKey(usuarioEmpresa => usuarioEmpresa.UsuarioId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne<Empresa>()
        .WithMany()
        .HasForeignKey(usuarioEmpresa => usuarioEmpresa.EmpresaId)
        .OnDelete(DeleteBehavior.Restrict);
});

modelBuilder.Entity<Rol>(entity =>
{
    entity.ToTable("Roles");

    entity.HasKey(rol => rol.Id);

    entity.Property(rol => rol.Nombre)
        .HasMaxLength(100)
        .IsRequired();

    entity.Property(rol => rol.Descripcion)
        .HasMaxLength(300);

    entity.Property(rol => rol.Activo)
        .HasDefaultValue(true);

    entity.HasIndex(rol => new
    {
        rol.EmpresaId,
        rol.Nombre
    }).IsUnique();

    entity.HasOne<Empresa>()
        .WithMany()
        .HasForeignKey(rol => rol.EmpresaId)
        .OnDelete(DeleteBehavior.Restrict);
});

modelBuilder.Entity<Permiso>(entity =>
{
    entity.ToTable("Permisos");

    entity.HasKey(permiso => permiso.Id);

    entity.Property(permiso => permiso.Codigo)
        .HasMaxLength(150)
        .IsRequired();

    entity.Property(permiso => permiso.Nombre)
        .HasMaxLength(150)
        .IsRequired();

    entity.Property(permiso => permiso.Modulo)
        .HasMaxLength(100)
        .IsRequired();

    entity.Property(permiso => permiso.Descripcion)
        .HasMaxLength(300);

    entity.Property(permiso => permiso.Activo)
        .HasDefaultValue(true);

    entity.HasIndex(permiso => permiso.Codigo)
        .IsUnique();
});

modelBuilder.Entity<RolPermiso>(entity =>
{
    entity.ToTable("RolPermisos");

    entity.HasKey(rolPermiso => new
    {
        rolPermiso.RolId,
        rolPermiso.PermisoId
    });

    entity.HasOne<Rol>()
        .WithMany()
        .HasForeignKey(rolPermiso => rolPermiso.RolId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne<Permiso>()
        .WithMany()
        .HasForeignKey(rolPermiso => rolPermiso.PermisoId)
        .OnDelete(DeleteBehavior.Cascade);
});

modelBuilder.Entity<UsuarioEmpresaRol>(entity =>
{
    entity.ToTable("UsuarioEmpresaRoles");

    entity.HasKey(usuarioEmpresaRol => new
    {
        usuarioEmpresaRol.UsuarioEmpresaId,
        usuarioEmpresaRol.RolId
    });

    entity.HasOne<UsuarioEmpresa>()
        .WithMany()
        .HasForeignKey(usuarioEmpresaRol => usuarioEmpresaRol.UsuarioEmpresaId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne<Rol>()
        .WithMany()
        .HasForeignKey(usuarioEmpresaRol => usuarioEmpresaRol.RolId)
        .OnDelete(DeleteBehavior.Restrict);
});


        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigurarMaestro<T>(ModelBuilder modelBuilder, string tabla) where T : RegistroInventario
    {
        var entity = modelBuilder.Entity<T>();
        entity.HasBaseType((Type?)null);
        entity.ToTable(tabla);
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
        entity.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
        entity.HasIndex(x => new { x.EmpresaId, x.Codigo }).IsUnique();
        entity.HasAlternateKey(x => new { x.EmpresaId, x.Id });
        entity.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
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
