using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Empresas;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Empresas;

public sealed class EmpresaService(ApplicationDbContext dbContext,IConfiguration? configuration=null) : IEmpresaService
{
    public async Task<IReadOnlyCollection<EmpresaResponse>> GetAllAsync(
        bool incluirInactivas,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Empresas.AsNoTracking();

        if (!incluirInactivas)
        {
            query = query.Where(empresa => empresa.Activa);
        }

        return await query
            .OrderBy(empresa => empresa.Nombre)
            .Select(empresa => ToResponse(empresa))
            .ToListAsync(cancellationToken);
    }

    public async Task<EmpresaResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Empresas
            .AsNoTracking()
            .Where(empresa => empresa.Id == id)
            .Select(empresa => ToResponse(empresa))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<EmpresaResponse> CreateAsync(CreateEmpresaRequest request, CancellationToken cancellationToken)
    {
        var nit = NormalizeNit(request.Nit);
        await EnsureNitIsAvailableAsync(nit, null, cancellationToken);

        var empresa = new Empresa
        {
            Nombre = request.Nombre.Trim(),
            CodigoInstitucion = await PrepararCodigo(request.CodigoInstitucion, null, cancellationToken),
            Nit = nit,
            RegimenIva = request.RegimenIva ?? "SinConfigurar"
        };

        dbContext.Empresas.Add(empresa);
        await dbContext.SaveChangesAsync(cancellationToken);

        await new SistemaContable.Api.Services.Seguridad.PermisoCatalogoService(dbContext).SincronizarAsync(cancellationToken);
        if(configuration!=null)await SistemaContable.Api.Services.Rh.RhReportesIniciales.Crear(dbContext,configuration,cancellationToken);
        return ToResponse(empresa);
    }

    public async Task<EmpresaResponse?> UpdateAsync(
        Guid id,
        UpdateEmpresaRequest request,
        CancellationToken cancellationToken)
    {
        var empresa = await dbContext.Empresas.SingleOrDefaultAsync(
            entity => entity.Id == id,
            cancellationToken);

        if (empresa is null)
        {
            return null;
        }

        var nit = NormalizeNit(request.Nit);
        await EnsureNitIsAvailableAsync(nit, id, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.CodigoInstitucion))
            empresa.CodigoInstitucion = await PrepararCodigo(request.CodigoInstitucion, id, cancellationToken);
        empresa.Nombre = request.Nombre.Trim();
        empresa.Nit = nit;
        if(request.RegimenIva!=null)empresa.RegimenIva=request.RegimenIva;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(empresa);
    }

    public async Task<bool> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var empresa = await dbContext.Empresas.SingleOrDefaultAsync(
            entity => entity.Id == id,
            cancellationToken);

        if (empresa is null)
        {
            return false;
        }

        if (empresa.Activa)
        {
            empresa.Activa = false;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    private async Task EnsureNitIsAvailableAsync(
        string? nit,
        Guid? empresaId,
        CancellationToken cancellationToken)
    {
        if (nit is null)
        {
            return;
        }

        var exists = await dbContext.Empresas.AnyAsync(
            empresa => empresa.Nit == nit && empresa.Id != empresaId,
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("Ya existe una empresa con ese NIT.");
        }
    }

    private async Task<string> PrepararCodigo(string? valor, Guid? id, CancellationToken ct) {
        if (string.IsNullOrWhiteSpace(valor)) return "";
        var codigo = SistemaContable.Api.Services.Seguridad.CodigoInstitucion.Normalizar(valor);
        if (!SistemaContable.Api.Services.Seguridad.CodigoInstitucion.Valido(codigo)) throw new ArgumentException("Revisa el identificador de institución.");
        if (await dbContext.Empresas.AnyAsync(x => x.Id != id && x.CodigoInstitucion == codigo, ct)) throw new InvalidOperationException("Ese identificador ya está asignado a otra institución.");
        return codigo;
    }
    private static string? NormalizeNit(string? nit) =>
        string.IsNullOrWhiteSpace(nit) ? null : nit.Trim().ToUpperInvariant();

    private static EmpresaResponse ToResponse(Empresa empresa) => new(
        empresa.Id,
        empresa.Nombre,
        empresa.Nit,
        empresa.Activa,
        empresa.CreatedAtUtc,
        empresa.UpdatedAtUtc,
        empresa.RegimenIva, empresa.CodigoInstitucion);
}
