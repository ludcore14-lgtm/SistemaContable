namespace SistemaContable.Api.Models.Entities;

public sealed class TiendaIntegracion : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public string Nombre { get; set; } = "";
    public string ApiKeyHash { get; set; } = "";
    public bool Activa { get; set; } = true;
    public DateTimeOffset? UltimoUsoUtc { get; set; }
}
