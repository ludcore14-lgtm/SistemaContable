namespace SistemaContable.Api.Models.Entities;

public sealed class PeriodoContable : AuditableEntity
{
    public Guid EmpresaId { get; set; }

    public int Anio { get; set; }

    public int Mes { get; set; }

    public DateOnly FechaInicio { get; set; }

    public DateOnly FechaFin { get; set; }

    public bool Cerrado { get; set; }
}