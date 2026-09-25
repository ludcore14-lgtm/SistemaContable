namespace SistemaContable.Api.Models.Entities;

public sealed class CorreccionCostoInventario : AuditableEntity
{
    public long Numero { get; set; }
    public Guid EmpresaId { get; set; }
    public Guid SolicitudId { get; set; }
    public Guid MovimientoId { get; set; }
    public long MovimientoNumero { get; set; }
    public Guid ValoracionId { get; set; }
    public Guid? CorreccionAnteriorId { get; set; }
    public decimal CantidadEntrada { get; set; }
    public decimal CantidadValorada { get; set; }
    public decimal CostoAnterior { get; set; }
    public decimal CostoNuevo { get; set; }
    public decimal ValorEntradaAnterior { get; set; }
    public decimal ValorEntradaNuevo { get; set; }
    public decimal Diferencia { get; set; }
    public decimal ValorAnterior { get; set; }
    public decimal ValorNuevo { get; set; }
    public decimal PromedioAnterior { get; set; }
    public decimal PromedioNuevo { get; set; }
    public string MonedaDocumento { get; set; } = "GTQ";
    public decimal CostoDocumento { get; set; }
    public decimal TipoCambio { get; set; }
    public string Motivo { get; set; } = "";
    public string Referencia { get; set; } = "";
    public Guid UsuarioId { get; set; }
    public string UsuarioNombre { get; set; } = "";
}
