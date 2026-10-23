namespace SistemaContable.Api.Models.Entities;
public sealed class EmpleadoActivo : AuditableEntity {
 public Guid EmpresaId {get;set;} public string Codigo {get;set;}=""; public string Nombre {get;set;}=""; public string Area {get;set;}=""; public bool Activo {get;set;}=true; public Guid Version {get;set;}=Guid.NewGuid();
}
public sealed class ControlActivoFijo : AuditableEntity {
 public Guid SolicitudId {get;set;} public string Huella {get;set;}="";
 public Guid EmpresaId {get;set;} public string Codigo {get;set;}=""; public Guid ArticuloId {get;set;} public string Nombre {get;set;}=""; public string? Serie {get;set;} public DateOnly FechaAdquisicion {get;set;} public decimal CostoReferenciaGtq {get;set;} public string ReferenciaAdquisicion {get;set;}=""; public string Ubicacion {get;set;}=""; public Guid? EmpleadoId {get;set;} public bool Baja {get;set;} public Guid Version {get;set;}=Guid.NewGuid();
}
public sealed class EventoActivoFijo : AuditableEntity {
 public Guid EmpresaId {get;set;} public Guid ActivoId {get;set;} public long Numero {get;set;} public string Tipo {get;set;}=""; public DateOnly Fecha {get;set;} public Guid? EmpleadoId {get;set;} public string Empleado {get;set;}=""; public string Ubicacion {get;set;}=""; public string Motivo {get;set;}=""; public string Usuario {get;set;}="";
}
