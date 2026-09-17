using System.ComponentModel.DataAnnotations;

namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class AsientoContableAnularDto
{
    [Required(ErrorMessage = "El motivo de anulación es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo de anulación no puede exceder los 500 caracteres.")]
    public string MotivoAnulacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El usuario que realiza la anulación es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El usuario que realiza la anulación no puede exceder los 100 caracteres.")]
    public string AnuladoPor { get; set; } = string.Empty;
}