using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Contabilidad;

public sealed class CuentaContableService(ApplicationDbContext dbContext)
    : ICuentaContableService
{
    public async Task<IReadOnlyList<CuentaContableRespuestaDto>> ObtenerPorEmpresaAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default)
    {
        var cuentas = await dbContext.CuentasContables
            .AsNoTracking()
            .Where(cuenta => cuenta.EmpresaId == empresaId)
            .OrderBy(cuenta => cuenta.Codigo)
            .ToListAsync(cancellationToken);

        return cuentas
            .Select(ToResponse)
            .ToList();
    }

    public async Task<CuentaContableRespuestaDto?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var cuenta = await dbContext.CuentasContables
            .AsNoTracking()
            .SingleOrDefaultAsync(
                cuenta => cuenta.Id == id &&
                          cuenta.EmpresaId == empresaId,
                cancellationToken);

        return cuenta is null ? null : ToResponse(cuenta);
    }

    public async Task<IReadOnlyList<CuentaContableJerarquicaRespuestaDto>>
        ObtenerJerarquicoPorEmpresaAsync(
            Guid empresaId,
            CancellationToken cancellationToken = default)
    {
        var cuentas = await dbContext.CuentasContables
            .AsNoTracking()
            .Where(cuenta => cuenta.EmpresaId == empresaId)
            .OrderBy(cuenta => cuenta.Codigo)
            .ToListAsync(cancellationToken);

        var cuentasPorId = cuentas.ToDictionary(cuenta => cuenta.Id);

        var cuentasJerarquicas = cuentas
            .Select(ToHierarchicalResponse)
            .ToDictionary(cuenta => cuenta.Id);

        foreach (var cuenta in cuentas)
        {
            if (cuenta.CuentaPadreId is null)
            {
                continue;
            }

            if (!cuentasPorId.ContainsKey(cuenta.CuentaPadreId.Value))
            {
                continue;
            }

            var cuentaPadre = cuentasJerarquicas[cuenta.CuentaPadreId.Value];

            cuentaPadre.Subcuentas.Add(
                cuentasJerarquicas[cuenta.Id]);
        }

        return cuentas
            .Where(cuenta => cuenta.CuentaPadreId is null)
            .Select(cuenta => cuentasJerarquicas[cuenta.Id])
            .ToList();
    }

    public async Task<CuentaContableRespuestaDto> CrearAsync(
        CuentaContableCrearDto dto,
        CancellationToken cancellationToken = default)
    {
        await EnsureEmpresaIsActiveAsync(
            dto.EmpresaId,
            cancellationToken);

        var cuenta = new CuentaContable
        {
            EmpresaId = dto.EmpresaId,
            CuentaPadreId = dto.CuentaPadreId,
            Codigo = NormalizeCode(dto.Codigo),
            Nombre = dto.Nombre.Trim(),
            Tipo = dto.Tipo,
            Activa = true
        };

        await ValidateAccountAsync(
            cuenta,
            cancellationToken);

        dbContext.CuentasContables.Add(cuenta);

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(cuenta);
    }

    public async Task<CuentaContableRespuestaDto?> ActualizarAsync(
        Guid empresaId,
        Guid id,
        CuentaContableActualizarDto dto,
        CancellationToken cancellationToken = default)
    {
        var cuenta = await dbContext.CuentasContables
            .SingleOrDefaultAsync(
                entity => entity.Id == id &&
                          entity.EmpresaId == empresaId,
                cancellationToken);

        if (cuenta is null)
        {
            return null;
        }

        cuenta.Codigo = NormalizeCode(dto.Codigo);
        cuenta.Nombre = dto.Nombre.Trim();
        cuenta.Tipo = dto.Tipo;
        cuenta.CuentaPadreId = dto.CuentaPadreId;
        cuenta.Activa = dto.Activa;

        await ValidateAccountAsync(
            cuenta,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(cuenta);
    }

    public async Task<bool> DesactivarAsync(
        Guid empresaId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var cuenta = await dbContext.CuentasContables
            .SingleOrDefaultAsync(
                entity => entity.Id == id &&
                          entity.EmpresaId == empresaId,
                cancellationToken);

        if (cuenta is null)
        {
            return false;
        }

        var tieneSubcuentasActivas =
            await dbContext.CuentasContables
                .AnyAsync(
                    child => child.CuentaPadreId == id &&
                             child.Activa,
                    cancellationToken);

        if (tieneSubcuentasActivas)
        {
            throw new InvalidOperationException(
                "No se puede desactivar una cuenta que tiene subcuentas activas.");
        }

        cuenta.Activa = false;

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureEmpresaIsActiveAsync(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var empresaExiste = await dbContext.Empresas
            .AnyAsync(
                empresa => empresa.Id == empresaId &&
                           empresa.Activa,
                cancellationToken);

        if (!empresaExiste)
        {
            throw new InvalidOperationException(
                "La empresa no existe o está inactiva.");
        }
    }

    private async Task ValidateAccountAsync(
        CuentaContable cuenta,
        CancellationToken cancellationToken)
    {
        var codigoExiste = await dbContext.CuentasContables
            .AnyAsync(
                other =>
                    other.EmpresaId == cuenta.EmpresaId &&
                    other.Codigo == cuenta.Codigo &&
                    other.Id != cuenta.Id,
                cancellationToken);

        if (codigoExiste)
        {
            throw new InvalidOperationException(
                "Ya existe una cuenta con ese código para esta empresa.");
        }

        if (cuenta.CuentaPadreId is null)
        {
            return;
        }

        if (cuenta.CuentaPadreId == cuenta.Id)
        {
            throw new InvalidOperationException(
                "Una cuenta no puede ser su propia cuenta padre.");
        }

        var parent = await dbContext.CuentasContables
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == cuenta.CuentaPadreId,
                cancellationToken);

        if (parent is null ||
            parent.EmpresaId != cuenta.EmpresaId)
        {
            throw new InvalidOperationException(
                "La cuenta padre no pertenece a la misma empresa.");
        }

        if (!parent.Activa)
        {
            throw new InvalidOperationException(
                "No se puede usar una cuenta padre inactiva.");
        }

        var ancestorId = parent.CuentaPadreId;

        while (ancestorId is not null)
        {
            if (ancestorId == cuenta.Id)
            {
                throw new InvalidOperationException(
                    "La jerarquía de cuentas no puede formar ciclos.");
            }

            ancestorId = await dbContext.CuentasContables
                .AsNoTracking()
                .Where(item => item.Id == ancestorId)
                .Select(item => item.CuentaPadreId)
                .SingleOrDefaultAsync(cancellationToken);
        }
    }

    private static string NormalizeCode(string code)
    {
        return code.Trim().ToUpperInvariant();
    }

    private static CuentaContableRespuestaDto ToResponse(
        CuentaContable cuenta)
    {
        return new CuentaContableRespuestaDto
        {
            Id = cuenta.Id,
            EmpresaId = cuenta.EmpresaId,
            CuentaPadreId = cuenta.CuentaPadreId,
            Codigo = cuenta.Codigo,
            Nombre = cuenta.Nombre,
            Tipo = cuenta.Tipo,
            Activa = cuenta.Activa
        };
    }

    private static CuentaContableJerarquicaRespuestaDto ToHierarchicalResponse(
        CuentaContable cuenta)
    {
        return new CuentaContableJerarquicaRespuestaDto
        {
            Id = cuenta.Id,
            EmpresaId = cuenta.EmpresaId,
            CuentaPadreId = cuenta.CuentaPadreId,
            Codigo = cuenta.Codigo,
            Nombre = cuenta.Nombre,
            Tipo = cuenta.Tipo,
            Activa = cuenta.Activa
        };
    }
}