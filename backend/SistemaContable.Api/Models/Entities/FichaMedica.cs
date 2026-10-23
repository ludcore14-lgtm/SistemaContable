namespace SistemaContable.Api.Models.Entities;

// Cada actualización conserva una revisión inmutable del expediente longitudinal.
public sealed class FichaMedica : AuditableEntity
{
    public Guid? ConsultaOrigenId { get; set; }
    public Guid EmpresaId { get; set; }
    public Guid PacienteId { get; set; }
    public int Version { get; set; }
    public string EstadoAlergias { get; set; } = "SinEvaluar";
    public string Alergias { get; set; } = "";
    public string AntecedentesPersonales { get; set; } = "";
    public string AntecedentesFamiliares { get; set; } = "";
    public string MedicamentosActuales { get; set; } = "";
    public Guid UsuarioId { get; set; }
    public string Profesional { get; set; } = "";
}
