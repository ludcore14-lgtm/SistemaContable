namespace SistemaContable.Api.Models.Entities;
public sealed class EventoAgenda:AuditableEntity{ [System.ComponentModel.DataAnnotations.Schema.NotMapped]public string CorreoAviso{get;set;}="";
 public Guid EmpresaId{get;set;} public string Titulo{get;set;}="";public string Tipo{get;set;}="Recordatorio";public DateOnly Fecha{get;set;}public TimeOnly Hora{get;set;}public TimeOnly Fin{get;set;}public string Responsable{get;set;}="";public string Contacto{get;set;}="";public string Notas{get;set;}="";public string Estado{get;set;}="Pendiente";public Guid? PacienteId{get;set;}public int Version{get;set;}=1;public string Usuario{get;set;}="";
}
public sealed class PacienteConsulta:AuditableEntity{ public Guid? ClienteId{get;set;}
 public Guid EmpresaId{get;set;}public string Nombre{get;set;}="";public string Contacto{get;set;}="";public string Responsable{get;set;}="";public string Identificacion{get;set;}="";public string Especie{get;set;}="";public DateOnly? Nacimiento{get;set;}
}
public sealed class ConsultaAgenda:AuditableEntity{ public string Diagnostico{get;set;}=""; public string FirmaImagen{get;set;}="";public string SelloImagen{get;set;}="";public string FirmanteNombre{get;set;}="";public string FirmanteColegiado{get;set;}="";
 public decimal? PesoKg{get;set;} public decimal? EstaturaCm{get;set;}
 [System.ComponentModel.DataAnnotations.Schema.NotMapped]
 public decimal? Imc=>PesoKg is >0 && EstaturaCm is >0 ? Math.Round(PesoKg.Value / ((EstaturaCm.Value/100m)*(EstaturaCm.Value/100m)),2,MidpointRounding.AwayFromZero) : null;

 public Guid EmpresaId{get;set;}public Guid PacienteId{get;set;}public Guid? CitaId{get;set;}public DateOnly Fecha{get;set;}public string Profesional{get;set;}="";public string Motivo{get;set;}="";public string Hallazgos{get;set;}="";public string Indicaciones{get;set;}="";public string Recetario{get;set;}="";public string Graduacion{get;set;}="";public string Usuario{get;set;}="";
}
