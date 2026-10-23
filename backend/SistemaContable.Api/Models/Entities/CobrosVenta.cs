namespace SistemaContable.Api.Models.Entities;
public sealed class CuentaCobrarVenta:AuditableEntity {
 public Guid EmpresaId {get;set;} public Guid FacturaId {get;set;} public Guid ClienteId {get;set;}
 public Guid AsientoId {get;set;} public Guid CuentaClienteId {get;set;} public Guid CuentaIngresoId {get;set;} public Guid? CuentaIvaId {get;set;}
 public string Moneda {get;set;}="GTQ";public decimal Total {get;set;} public decimal TipoCambio {get;set;} public decimal TotalGtq {get;set;}
 public DateOnly Fecha {get;set;} public DateOnly Vencimiento {get;set;} public string Usuario {get;set;}="";
}
public sealed class CobroVenta:AuditableEntity {
 public Guid EmpresaId {get;set;} public Guid CuentaCobrarId {get;set;} public Guid SolicitudId {get;set;} public Guid AsientoId {get;set;} public Guid CuentaCajaId {get;set;}
 public decimal Importe {get;set;} public DateOnly Fecha {get;set;} public string Metodo {get;set;}="";public string Referencia {get;set;}="";public string Usuario {get;set;}="";public string Huella {get;set;}="";
 public bool Anulado {get;set;} public string? MotivoAnulacion {get;set;} public string? AnuladoPor {get;set;} public DateTimeOffset? AnuladoUtc {get;set;}
}

public sealed class ConfiguracionVentaContable {
 public Guid EmpresaId {get;set;} public Guid CuentaClienteGTQ {get;set;} public Guid? CuentaClienteUSD {get;set;} public Guid CuentaIngreso {get;set;} public Guid? CuentaIva {get;set;} public Guid? CajaGTQ {get;set;} public Guid? CajaUSD {get;set;} public Guid? TarjetasGTQ {get;set;} public Guid? TarjetasUSD {get;set;} public string Usuario {get;set;}="";public DateTimeOffset ActualizadaUtc {get;set;}
}
