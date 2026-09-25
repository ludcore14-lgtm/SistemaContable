using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Seguridad;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class RolService : IRolService
{
    private readonly ApplicationDbContext _dbContext;

    public RolService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<RolResponse>> ObtenerPorEmpresaAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .Where(x => x.EmpresaId == empresaId)
            .OrderBy(x => x.Nombre)
            .Select(x => new RolResponse
            {
                Id = x.Id,
                EmpresaId = x.EmpresaId,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<RolResponse?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid rolId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .Where(x =>
                x.Id == rolId &&
                x.EmpresaId == empresaId)
            .Select(x => new RolResponse
            {
                Id = x.Id,
                EmpresaId = x.EmpresaId,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Activo = x.Activo
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<RolResponse?> CrearAsync(
        Guid empresaId,
        CrearRolRequest request,
        CancellationToken cancellationToken = default)
    {
        var empresaExiste = await _dbContext.Empresas
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == empresaId && x.Activa,
                cancellationToken);

        if (!empresaExiste)
        {
            return null;
        }

        var nombre = request.Nombre.Trim();
        var descripcion = request.Descripcion?.Trim();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            return null;
        }

        var nombreExiste = await _dbContext.Roles
            .AsNoTracking()
            .AnyAsync(
                x => x.EmpresaId == empresaId &&
                     x.Nombre.ToLower() == nombre.ToLower(),
                cancellationToken);

        if (nombreExiste)
        {
            return null;
        }

        var rol = new Rol
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Nombre = nombre,
            Descripcion = string.IsNullOrWhiteSpace(descripcion)
                ? null
                : descripcion,
            Activo = true
        };

        _dbContext.Roles.Add(rol);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new RolResponse
        {
            Id = rol.Id,
            EmpresaId = rol.EmpresaId,
            Nombre = rol.Nombre,
            Descripcion = rol.Descripcion,
            Activo = rol.Activo
        };
    }

    public async Task<RolResponse?> ActualizarAsync(
        Guid empresaId,
        Guid rolId,
        ActualizarRolRequest request,
        CancellationToken cancellationToken = default)
    {
        var empresaExiste = await _dbContext.Empresas
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == empresaId && x.Activa,
                cancellationToken);

        if (!empresaExiste)
        {
            return null;
        }

        var rol = await _dbContext.Roles
            .FirstOrDefaultAsync(
                x => x.Id == rolId &&
                     x.EmpresaId == empresaId,
                cancellationToken);

        if (rol is null)
        {
            return null;
        }

        var nombre = request.Nombre.Trim();
        var descripcion = request.Descripcion?.Trim();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            return null;
        }

        var nombreExiste = await _dbContext.Roles
            .AsNoTracking()
            .AnyAsync(
                x => x.EmpresaId == empresaId &&
                    x.Id != rolId &&
                    x.Nombre.ToLower() == nombre.ToLower(),
                cancellationToken);

        if (nombreExiste)
        {
            return null;
        }

        rol.Nombre = nombre;
        rol.Descripcion = string.IsNullOrWhiteSpace(descripcion)
            ? null
            : descripcion;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new RolResponse
        {
            Id = rol.Id,
            EmpresaId = rol.EmpresaId,
            Nombre = rol.Nombre,
            Descripcion = rol.Descripcion,
            Activo = rol.Activo
        };
    }

}