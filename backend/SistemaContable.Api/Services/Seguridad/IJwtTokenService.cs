using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Seguridad;

public interface IJwtTokenService
{
    string GenerateToken(
        Usuario usuario,
        Guid? empresaId = null,
        IEnumerable<string>? roles = null,
        IEnumerable<string>? permisos = null);
}