namespace SistemaContable.Api.Models.Entities;
public sealed class NotaCreditoCompra:AuditableEntity {
 public Guid EmpresaId {get;set;} public Guid ProveedorId {get;set;} public Guid FacturaId {get;set;} public Guid SolicitudId {get;set;} public Guid AsientoId {get;set;}
 public string Tratamiento {get;set;}="Devolucion"; public Guid? CuentaBonificacionId {get;set;}
 public DateOnly Fecha {get;set;} public DateOnly FechaDocumento {get;set;}
 public string Serie {get;set;}=""; public string Numero {get;set;}=""; public string Motivo {get;set;}=""; public string Usuario {get;set;}=""; public string HuellaSolicitud {get;set;}="";
 public decimal Neto {get;set;} public decimal Iva {get;set;} public decimal Total {get;set;} public decimal NetoGtq {get;set;} public decimal IvaGtq {get;set;} public decimal TotalGtq {get;set;}
}
public sealed class LineaNotaCreditoCompra {
 public Guid Id {get;set;}=Guid.NewGuid(); public Guid NotaId {get;set;} public Guid LineaFacturaId {get;set;} public Guid? MovimientoId {get;set;} public decimal Cantidad {get;set;} public decimal Neto {get;set;} public decimal ReduccionInventarioGtq {get;set;} public decimal? ValorAnterior {get;set;} public decimal? ValorNuevo {get;set;} public decimal? CantidadValorada {get;set;}
}
