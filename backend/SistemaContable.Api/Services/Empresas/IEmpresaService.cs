using SistemaContable.Api.DTOs.Empresas;

namespace SistemaContable.Api.Services.Empresas;

public interface IEmpresaService
{
    Task<IReadOnlyCollection<EmpresaResponse>> GetAllAsync(bool incluirInactivas, CancellationToken cancellationToken);
    Task<EmpresaResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<EmpresaResponse> CreateAsync(CreateEmpresaRequest request, CancellationToken cancellationToken);
    Task<EmpresaResponse?> UpdateAsync(Guid id, UpdateEmpresaRequest request, CancellationToken cancellationToken);
    Task<bool> DeactivateAsync(Guid id, CancellationToken cancellationToken);
}
