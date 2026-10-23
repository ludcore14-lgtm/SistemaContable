using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;

namespace SistemaContable.Api.Data;

public sealed partial class ApplicationDbContext
{
    public override int SaveChanges(bool acceptAllChangesOnSuccess) => SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var cambios = ChangeTracker.Entries<Usuario>().Where(e => e.State == EntityState.Added ||
            e.State == EntityState.Modified && (e.Property(x => x.Activo).IsModified || e.Property(x => x.EmpresaId).IsModified)).ToArray();
        var empresas = cambios.Where(e => e.Entity.Activo && !e.Entity.EsPropietario && e.Entity.EmpresaId != null)
            .Select(e => e.Entity.EmpresaId!.Value).Distinct().Order().ToArray();
        if (empresas.Length == 0) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        var propia = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            foreach (var empresa in empresas)
            {
                await Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sp_getapplock @Resource={"Kensei.Licencia." + empresa}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51001, 'No se pudo reservar el cupo.', 1;", cancellationToken);
                if (await LicenciasEmpresa.AnyAsync(x => x.EmpresaId == empresa && x.Revision == 0, cancellationToken)) continue;
                var contrato = await new LicenciasService(this, LicenciaConfig ?? new ConfigurationBuilder().Build()).Leer(empresa, cancellationToken);
                if (contrato == null) continue;
                var ids = await Usuarios.AsNoTracking().Where(x => x.EmpresaId == empresa && x.Activo && !x.EsPropietario).Select(x => x.Id).ToListAsync(cancellationToken);
                var efectivos = ids.ToHashSet();
                foreach (var e in ChangeTracker.Entries<Usuario>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
                {
                    efectivos.Remove(e.Entity.Id);
                    if (e.State != EntityState.Deleted && e.Entity.EmpresaId == empresa && e.Entity.Activo && !e.Entity.EsPropietario) efectivos.Add(e.Entity.Id);
                }
                if (efectivos.Count > contrato.UsuariosActivos)
                    throw new InvalidOperationException($"Se alcanzó el cupo de {contrato.UsuariosActivos} usuarios activos de esta empresa. Desactiva una cuenta o amplía la licencia.");
            }
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (propia != null) await propia.CommitAsync(cancellationToken);
            return result;
        }
        finally { if (propia != null) await propia.DisposeAsync(); }
    }
}
