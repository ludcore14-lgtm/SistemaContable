namespace SistemaContable.Api.Services.Seguridad;

public sealed record DefinicionPermiso(
    string Codigo,
    string Nombre,
    string Modulo,
    string Descripcion);