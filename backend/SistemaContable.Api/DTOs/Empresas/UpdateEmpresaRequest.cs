using System.ComponentModel.DataAnnotations;

namespace SistemaContable.Api.DTOs.Empresas;

public sealed class UpdateEmpresaRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 200 caracteres.")]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(64)] public string? CodigoInstitucion { get; init; }

    [StringLength(25, ErrorMessage = "El NIT no puede exceder 25 caracteres.")]
    [RegularExpression("^(General|Pequeno|SinConfigurar)$")]
    public string? RegimenIva { get; init; }

    [StringLength(25)]
    public string? Nit { get; init; }
}
