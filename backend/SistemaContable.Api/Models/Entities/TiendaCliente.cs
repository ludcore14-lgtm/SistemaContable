namespace SistemaContable.Api.Models.Entities;

// Buyer identity for the public storefront. It is intentionally separate from Usuario
// so registering a shopper never creates an ERP seat or consumes a license.
public sealed class TiendaCliente : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public string Correo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTimeOffset? TokenHastaUtc { get; set; }
}
