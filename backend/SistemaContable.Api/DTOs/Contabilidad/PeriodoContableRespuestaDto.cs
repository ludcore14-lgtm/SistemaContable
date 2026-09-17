namespace SistemaContable.Api.DTOs.Contabilidad;

public sealed class PeriodoContableRespuestaDto
{
    public Guid Id { get; set; }

    public Guid EmpresaId { get; set; }

    public int Anio { get; set; }

    public int Mes { get; set; }

    public DateOnly FechaInicio { get; set; }

    public DateOnly FechaFin { get; set; }

    public bool Cerrado { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }
}