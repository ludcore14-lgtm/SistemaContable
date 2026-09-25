namespace SistemaContable.Api.Models.Entities;

public sealed class ValoracionInventario : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid ArticuloId { get; set; }
    public Guid SolicitudId { get; set; }
    public string Moneda { get; set; } = "";
    public decimal CantidadApertura { get; set; }
    public string MonedaDocumento { get; set; } = "GTQ";
    public decimal CostoDocumento { get; set; }
    public decimal TipoCambio { get; set; }
    public decimal CostoApertura { get; set; }
    public decimal CantidadValorada { get; set; }
    public decimal ValorTotal { get; set; }
    public string Motivo { get; set; } = "";
    public string Referencia { get; set; } = "";
    public Guid UsuarioId { get; set; }
    public string UsuarioNombre { get; set; } = "";
}
public sealed class CostoMovimientoInventario
{
    public Guid MovimientoId { get; set; }
    public Guid ValoracionId { get; set; }
    public decimal? CostoEntrada { get; set; }
    public string? MonedaDocumento { get; set; }
    public decimal? CostoDocumento { get; set; }
    public decimal? TipoCambio { get; set; }
    public decimal CostoAplicado { get; set; }
    public decimal ValorMovimiento { get; set; }
    public decimal CantidadFinal { get; set; }
    public decimal ValorFinal { get; set; }
}
