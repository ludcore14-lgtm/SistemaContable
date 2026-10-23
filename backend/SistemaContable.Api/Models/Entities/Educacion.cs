namespace SistemaContable.Api.Models.Entities;

public sealed class EduEstudiante : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Programa { get; set; } = "";
    public Guid? PeriodoId { get; set; }
    public Guid? CarreraId { get; set; }
    public string Correo { get; set; } = "";
    public string Telefono { get; set; } = "";
    public bool Activo { get; set; } = true;
    public bool RecibirRecordatorios { get; set; } = true;
}

public sealed class EduCargo : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid EstudianteId { get; set; }
    public Guid? CarreraId { get; set; }
    public DateOnly Mes { get; set; }
    public Guid? PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = "";
    public string Concepto { get; set; } = "Mensualidad";
    public DateOnly? Vencimiento { get; set; }
    public decimal Mensualidad { get; set; }
    public Guid SolicitudId { get; set; }
    public Guid AsientoId { get; set; }
    public Guid CuentaCobrarId { get; set; }
    public Guid CuentaIngresoMoraId { get; set; }
    public string Usuario { get; set; } = "";
    public bool Anulado { get; set; }
    public string MotivoAnulacion { get; set; } = "";
    public string AnuladoPor { get; set; } = "";
}

public sealed class EduPago : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid CargoId { get; set; }
    public Guid SolicitudId { get; set; }
    public string Huella { get; set; } = "";
    public string Numero { get; set; } = "";
    public DateOnly Fecha { get; set; }
    public decimal Mensualidad { get; set; }
    public decimal Mora { get; set; }
    public decimal SaldoMensualidadDespues { get; set; }
    public decimal SaldoMoraDespues { get; set; }
    public Guid CuentaCajaId { get; set; }
    public Guid AsientoId { get; set; }
    public string Metodo { get; set; } = "";
    public string Referencia { get; set; } = "";
    public string Usuario { get; set; } = "";
    public bool Anulado { get; set; }
    public string MotivoAnulacion { get; set; } = "";
    public string AnuladoPor { get; set; } = "";
}

public sealed class EduConfiguracion : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid? CuentaCobrarId { get; set; }
    public Guid? CuentaIngresoId { get; set; }
    public Guid? CuentaIngresoMoraId { get; set; }
    public bool RecordatoriosActivos { get; set; }
    public Guid? UsuarioCorreoId { get; set; }
    public int HoraRecordatorio { get; set; } = 9;
}

public sealed class EduAviso : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid EstudianteId { get; set; }
    public DateOnly Fecha { get; set; }
    public Guid CorreoId { get; set; }
}

public sealed class EduCarrera : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Mensualidad { get; set; }
    public bool Activa { get; set; } = true;
    public Guid Version { get; set; } = Guid.NewGuid();
}

public sealed class EduLote : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid SolicitudId { get; set; }
    public string Huella { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string ResultadoJson { get; set; } = "";
}

public sealed class EduPeriodo : AuditableEntity {
    public Guid EmpresaId { get; set; }
    public Guid CarreraId { get; set; }
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = "Semestre";
    public DateOnly Inicio { get; set; }
    public DateOnly Fin { get; set; }
    public decimal Mensualidad { get; set; }
    public decimal Inscripcion { get; set; }
    public decimal Graduacion { get; set; }
    public string Cursos { get; set; } = "";
    public Guid Version { get; set; } = Guid.NewGuid();
}
