using System.ComponentModel.DataAnnotations;
namespace SistemaContable.Api.Models.Entities;
public sealed class AvisoInterno {
 public Guid Id {get;set;}=Guid.NewGuid();public Guid EmpresaId {get;set;}public Guid EmisorId {get;set;}public Guid UsuarioId {get;set;}public Guid SolicitudId {get;set;}
 [MaxLength(64)]public string Huella {get;set;}="";
 [MaxLength(200)]public string Titulo {get;set;}="";
 [MaxLength(20000)]public string Mensaje {get;set;}="";
 [MaxLength(20)]public string TipoOrigen {get;set;}="Recordatorio";
 public Guid OrigenId {get;set;}public int? VersionOrigen {get;set;}public DateTimeOffset EnviarUtc {get;set;}public DateTimeOffset? LeidoUtc {get;set;}public DateTimeOffset CreatedAtUtc {get;set;}=DateTimeOffset.UtcNow;
}
