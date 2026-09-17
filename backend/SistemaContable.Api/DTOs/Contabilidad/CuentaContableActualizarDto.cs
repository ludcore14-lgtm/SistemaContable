using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class CuentaContableActualizarDto
{
    public Guid? CuentaPadreId { get; set; }

    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    public TipoCuenta Tipo { get; set; }

    public bool Activa { get; set; }
}