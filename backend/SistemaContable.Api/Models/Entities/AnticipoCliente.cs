namespace SistemaContable.Api.Models.Entities;
public sealed class AnticipoCliente:AuditableEntity {
 public Guid EmpresaId{get;set;} public Guid ClienteId{get;set;} public Guid? OrdenId{get;set;} public Guid SolicitudId{get;set;} public string Huella{get;set;}=""; public string Numero{get;set;}="";public string Moneda{get;set;}="GTQ";public decimal Importe{get;set;}public decimal TipoCambio{get;set;}=1;public Guid CuentaAnticipoId{get;set;}public Guid CuentaCajaId{get;set;}public Guid AsientoId{get;set;} public string Metodo{get;set;}="";public string Referencia{get;set;}="";public string Usuario{get;set;}="";public DateOnly Fecha{get;set;}
}
public sealed class UsoAnticipoCliente:AuditableEntity {
 public Guid EmpresaId{get;set;}public Guid AnticipoId{get;set;}public Guid SolicitudId{get;set;}public Guid? CobroId{get;set;}public Guid AsientoId{get;set;}public decimal Importe{get;set;}public string Tipo{get;set;}="Aplicacion";public string Motivo{get;set;}="";public string Usuario{get;set;}="";
}
