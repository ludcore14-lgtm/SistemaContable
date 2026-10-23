namespace SistemaContable.Api.Models.Entities;
public sealed class ContabilidadActivo : AuditableEntity {
 public Guid EmpresaId {get;set;} public Guid ActivoId {get;set;} public Guid BodegaId {get;set;}
 public DateOnly FechaCapitalizacion {get;set;} public DateOnly InicioDepreciacion {get;set;} public int VidaMeses {get;set;}
 public decimal Costo {get;set;} public decimal Residual {get;set;} public decimal Acumulada {get;set;}
 public Guid CuentaActivoId {get;set;} public Guid CuentaAcumuladaId {get;set;} public Guid CuentaGastoId {get;set;} public Guid CuentaGananciaId {get;set;} public Guid CuentaPerdidaId {get;set;}
 public DateOnly? UltimoMes {get;set;} public DateOnly? FechaBaja {get;set;} public bool Baja {get;set;} public Guid Version {get;set;}=Guid.NewGuid();
}
public sealed class OperacionContableActivo : AuditableEntity {
 public Guid EmpresaId {get;set;} public Guid ActivoId {get;set;} public Guid SolicitudId {get;set;} public string Tipo {get;set;}=""; public DateOnly Fecha {get;set;}
 public Guid AsientoId {get;set;} public Guid? MovimientoId {get;set;} public decimal Importe {get;set;} public string Motivo {get;set;}=""; public string Usuario {get;set;}=""; public string Huella {get;set;}=""; public string ResultadoJson {get;set;}="";
}
