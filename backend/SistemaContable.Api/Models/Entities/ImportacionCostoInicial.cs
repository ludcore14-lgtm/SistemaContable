namespace SistemaContable.Api.Models.Entities;
public sealed class ImportacionCostoInicial:AuditableEntity { public Guid EmpresaId{get;set;}public Guid SolicitudId{get;set;}public Guid UsuarioId{get;set;}public string Usuario{get;set;}="";public string Huella{get;set;}="";public int Registros{get;set;}public string ResultadoJson{get;set;}=""; }
