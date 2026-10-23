namespace SistemaContable.Api.Models.Entities;

public sealed class AplicacionSaldoProveedor : AuditableEntity
{
    public Guid EmpresaId { get; set; }

    public Guid ProveedorId { get; set; }

    // Nota de crédito que originó el saldo a favor.
    public Guid NotaCreditoId { get; set; }

    // Factura donde originalmente quedó registrado el crédito.
    public Guid FacturaOrigenId { get; set; }

    // Factura a la que se aplica el saldo a favor.
    public Guid FacturaDestinoId { get; set; }

    // Protege contra reintentos de la misma solicitud.
    public Guid SolicitudId { get; set; }

    public DateOnly Fecha { get; set; }

    public string Moneda { get; set; } = "GTQ";

    public decimal Importe { get; set; }

    public string Usuario { get; set; } = "";

    public string HuellaSolicitud { get; set; } = "";
}