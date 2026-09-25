using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class PermisoCatalogoService : IPermisoCatalogoService
{
    private readonly ApplicationDbContext _dbContext;

    public PermisoCatalogoService(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SincronizarAsync(
        CancellationToken cancellationToken = default)
    {
        var permisosExistentes = await _dbContext.Permisos
            .ToDictionaryAsync(
                x => x.Codigo,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (var definicion in CatalogoPermisos.Todos)
        {
            if (!permisosExistentes.TryGetValue(
                    definicion.Codigo,
                    out var permiso))
            {
                permiso = new Permiso
                {
                    Id = Guid.NewGuid(),
                    Codigo = definicion.Codigo,
                    Nombre = definicion.Nombre,
                    Modulo = definicion.Modulo,
                    Descripcion = definicion.Descripcion,
                    Activo = true
                };

                _dbContext.Permisos.Add(permiso);

                permisosExistentes[definicion.Codigo] = permiso;

                continue;
            }

            permiso.Nombre = definicion.Nombre;
            permiso.Modulo = definicion.Modulo;
            permiso.Descripcion = definicion.Descripcion;

            // Si el permiso sigue formando parte del catálogo oficial,
            // debe permanecer activo.
            permiso.Activo = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}