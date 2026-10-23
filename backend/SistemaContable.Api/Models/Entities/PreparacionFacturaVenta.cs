namespace SistemaContable.Api.Models.Entities;
public sealed class PreparacionFacturaVenta:AuditableEntity {
 public Guid EmpresaId {get;set;}
 public Guid? EntregaId {get;set;}
 public string Modalidad {get;set;}="DesdeEntrega";
 public string BodegaNombre {get;set;}="";
 public string MovimientosJson {get;set;}="[]";
 public Guid SolicitudId {get;set;}
 public string HuellaSolicitud {get;set;}="";
 public string Numero {get;set;}="";
 public string EntregaNumero {get;set;}="";
 public string OrdenNumero {get;set;}="";
 public string Estado {get;set;}="PendienteFEL";
 public DateOnly Fecha {get;set;}
 public DateOnly Vencimiento {get;set;}
 public string DatosJson {get;set;}="{}";
 public string AuditoriaJson {get;set;}="[]";
 public decimal Total {get;set;}
 public Guid Version {get;set;}=Guid.NewGuid();
}
