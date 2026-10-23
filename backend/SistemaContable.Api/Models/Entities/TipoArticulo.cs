namespace SistemaContable.Api.Models.Entities;
public sealed class TipoArticulo:AuditableEntity {
 public Guid EmpresaId{get;set;}public string Codigo{get;set;}="";public string Nombre{get;set;}="";public string Comportamiento{get;set;}="Venta";public string Prefijo{get;set;}="VEN-";public int Digitos{get;set;}=6;public int NumeroInicial{get;set;}=1;public bool Activo{get;set;}=true;public Guid Version{get;set;}=Guid.NewGuid();public string Usuario{get;set;}="";
}
