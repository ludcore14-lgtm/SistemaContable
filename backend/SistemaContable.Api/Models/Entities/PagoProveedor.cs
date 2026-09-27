namespace SistemaContable.Api.Models.Entities;
public sealed class PagoProveedor : AuditableEntity {
 public Guid EmpresaId {get;set;}
 public Guid FacturaId {get;set;}
 public Guid SolicitudId {get;set;}
 public Guid AsientoId {get;set;}
 public Guid CuentaSalidaId {get;set;}
 public Guid? CuentaDiferenciaId {get;set;}
 public DateOnly Fecha {get;set;}
 public string Referencia {get;set;}="";
 public string Metodo {get;set;}="";
 public string Moneda {get;set;}="GTQ";
 public decimal Importe {get;set;}
 public decimal TipoCambio {get;set;}
 public decimal SalidaGtq {get;set;}
 public decimal DeudaCanceladaGtq {get;set;}
 public decimal DiferenciaGtq {get;set;}
 public string Usuario {get;set;}="";
 public string HuellaSolicitud {get;set;}="";
}
