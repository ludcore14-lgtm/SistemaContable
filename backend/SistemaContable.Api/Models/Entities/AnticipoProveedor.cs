namespace SistemaContable.Api.Models.Entities;

public sealed class AnticipoProveedor : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid ProveedorId { get; set; }
    public Guid SolicitudId { get; set; }
    public Guid AsientoId { get; set; }
    public Guid CuentaAnticipoId { get; set; }
    public Guid CuentaSalidaId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Moneda { get; set; } = "GTQ";
    public decimal Importe { get; set; }
    public decimal TipoCambio { get; set; } = 1;
    public decimal ImporteGtq { get; set; }
    public string Referencia { get; set; } = "";
    public string Metodo { get; set; } = "Transferencia";
    public string Usuario { get; set; } = "";
    public string HuellaSolicitud { get; set; } = "";
}

public sealed class AplicacionAnticipoProveedor : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid AnticipoId { get; set; }
    public Guid FacturaId { get; set; }
    public Guid SolicitudId { get; set; }
    public Guid AsientoId { get; set; }
    public DateOnly Fecha { get; set; }
    public decimal Importe { get; set; }
    public decimal AnticipoConsumidoGtq { get; set; }
    public decimal DeudaCanceladaGtq { get; set; }
    public decimal DiferenciaGtq { get; set; }
    public string Usuario { get; set; } = "";
    public string HuellaSolicitud { get; set; } = "";
}

// Una reversión completa del registro o de una aplicación, nunca de ambos.
public sealed class ReversionAnticipoProveedor : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid? AnticipoId { get; set; }
    public Guid? AplicacionId { get; set; }
    public Guid SolicitudId { get; set; }
    public Guid AsientoId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Motivo { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string HuellaSolicitud { get; set; } = "";
}
