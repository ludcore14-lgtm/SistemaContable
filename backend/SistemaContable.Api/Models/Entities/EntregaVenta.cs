namespace SistemaContable.Api.Models.Entities;
public sealed class EntregaVenta : AuditableEntity {
 public Guid EmpresaId {get;set;}
 public Guid OrdenId {get;set;}
 public Guid BodegaId {get;set;}
 public Guid SolicitudId {get;set;}
 public string SolicitudJson {get;set;}="";
 public string Numero {get;set;}="";
 public string OrdenNumero {get;set;}="";
 public string BodegaNombre {get;set;}="";
 public string DatosJson {get;set;}="{}";
 public DateOnly Fecha {get;set;}
 public Guid UsuarioId {get;set;}
 public string Usuario {get;set;}="";
 public string? Observaciones {get;set;}
}
public sealed class LineaEntregaVenta {
 public Guid Id {get;set;}=Guid.NewGuid();
 public Guid EntregaId {get;set;}
 public int LineaOrden {get;set;}
 public decimal Cantidad {get;set;}
 public Guid MovimientoId {get;set;}
}
