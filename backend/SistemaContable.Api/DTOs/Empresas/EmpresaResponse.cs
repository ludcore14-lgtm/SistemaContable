namespace SistemaContable.Api.DTOs.Empresas;

public sealed record EmpresaResponse(
    Guid Id,
    string Nombre,
    string? Nit,
    bool Activa,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    string RegimenIva,
    string CodigoInstitucion);
