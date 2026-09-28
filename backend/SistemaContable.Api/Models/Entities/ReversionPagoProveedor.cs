namespace SistemaContable.Api.Models.Entities;
public sealed class ReversionPagoProveedor : AuditableEntity {
 public Guid EmpresaId {get;set;}
 public Guid PagoId {get;set;}
 public Guid SolicitudId {get;set;}
 public Guid AsientoId {get;set;}
 public DateOnly Fecha {get;set;}
 public string Motivo {get;set;}="";
 public string Usuario {get;set;}="";
 public string HuellaSolicitud {get;set;}="";
}
