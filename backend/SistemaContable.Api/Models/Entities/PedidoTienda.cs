namespace SistemaContable.Api.Models.Entities;

// Stable, ERP-neutral order envelope. A future adapter can map this to other ERP APIs.
public sealed class PedidoTienda : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid? TiendaClienteId { get; set; }
    public string ClienteNombre { get; set; } = "";
    public string ClienteCorreo { get; set; } = "";
    public string ClienteTelefono { get; set; } = "";
    public string Origen { get; set; } = "TiendaKensei";
    public string Numero { get; set; } = "";
    public string Estado { get; set; } = "PendienteRevision";
    public string Moneda { get; set; } = "GTQ";
    public decimal Total { get; set; }
    public string LineasJson { get; set; } = "[]";
    public string DireccionEntrega { get; set; } = "";
    public string? ReferenciaERP { get; set; }
}
