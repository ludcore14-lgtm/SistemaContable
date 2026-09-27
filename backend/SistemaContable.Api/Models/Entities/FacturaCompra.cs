namespace SistemaContable.Api.Models.Entities;
public sealed class FacturaCompra : AuditableEntity
{
 public Guid EmpresaId {get;set;}
 public Guid ProveedorId {get;set;}
 public Guid SolicitudId {get;set;}
 public Guid UsuarioId {get;set;}
 public string Usuario {get;set;}="";
 public string ProveedorNombre {get;set;}="";
 public string? ProveedorIdentificacion {get;set;}
 public string Referencia {get;set;}="";
 public DateOnly Fecha {get;set;}
 public DateOnly FechaContable {get;set;}
 public bool ConEntradaMercancia {get;set;}
 public bool EsFel {get;set;}
 public string? AutorizacionFel {get;set;}
 public string? SerieFel {get;set;}
 public string? NumeroFel {get;set;}
 public string? TipoDte {get;set;}

 public DateOnly Vencimiento {get;set;}
 public string Moneda {get;set;}="GTQ";
 public decimal TipoCambio {get;set;}
 public string Tratamiento {get;set;}="";
 public string MotivoFiscal {get;set;}="";
 public bool CreditoFiscalConfirmado {get;set;}
 public decimal Neto {get;set;}
 public decimal Iva {get;set;}
 public decimal Total {get;set;}
 public decimal NetoGtq {get;set;}
 public decimal IvaGtq {get;set;}
 public decimal TotalGtq {get;set;}
 public Guid CuentaProveedorId {get;set;}
 public Guid? CuentaIvaId {get;set;}
 public Guid AsientoId {get;set;}
 public string HuellaSolicitud {get;set;}="";
}
public sealed class LineaFacturaCompra
{
 public Guid Id {get;set;}=Guid.NewGuid();
 public Guid EmpresaId {get;set;}
 public Guid FacturaId {get;set;}
 public Guid MovimientoId {get;set;}
 public long MovimientoNumero {get;set;}
 public string Articulo {get;set;}="";
 public decimal Cantidad {get;set;}
 public decimal Costo {get;set;}
 public decimal Neto {get;set;}
 public decimal ImportePendienteGtq {get;set;}
}
