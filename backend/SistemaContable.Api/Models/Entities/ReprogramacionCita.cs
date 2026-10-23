namespace SistemaContable.Api.Models.Entities;

public sealed class ReprogramacionCita : AuditableEntity
{
 public Guid EmpresaId { get; set; }
 public Guid CitaId { get; set; }
 public DateOnly FechaAnterior { get; set; }
 public TimeOnly HoraAnterior { get; set; }
 public TimeOnly FinAnterior { get; set; }
 public string ProfesionalAnterior { get; set; } = "";
 public DateOnly FechaNueva { get; set; }
 public TimeOnly HoraNueva { get; set; }
 public TimeOnly FinNueva { get; set; }
 public string ProfesionalNuevo { get; set; } = "";
 public string Motivo { get; set; } = "";
 public Guid UsuarioId { get; set; }
 public string Usuario { get; set; } = "";
 public int VersionCita { get; set; }
}
