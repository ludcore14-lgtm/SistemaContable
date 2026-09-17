using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class CuentaContableJerarquicaRespuestaDto
{
    public Guid Id { get; set; }

    public Guid EmpresaId { get; set; }

    public Guid? CuentaPadreId { get; set; }

    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    public TipoCuenta Tipo { get; set; }

    public bool Activa { get; set; }

    public List<CuentaContableJerarquicaRespuestaDto> Subcuentas { get; set; } = [];
}