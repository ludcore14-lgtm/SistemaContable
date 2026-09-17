using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class CuentaContableRespuestaDto
{
    public Guid Id { get; set; }

    public Guid EmpresaId { get; set; }

    public Guid? CuentaPadreId { get; set; }

    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    public TipoCuenta Tipo { get; set; }

    public bool Activa { get; set; }
}