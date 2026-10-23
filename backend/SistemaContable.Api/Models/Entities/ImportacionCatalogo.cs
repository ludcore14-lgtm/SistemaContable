namespace SistemaContable.Api.Models.Entities;
public sealed class ImportacionCatalogo:AuditableEntity {public Guid EmpresaId{get;set;}public Guid SolicitudId{get;set;}public string Huella{get;set;}="";public string Usuario{get;set;}="";public int Registros{get;set;}}
