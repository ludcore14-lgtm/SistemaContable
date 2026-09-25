namespace SistemaContable.Api.Models.Entities;
public sealed class IntegracionInventario : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid SolicitudId { get; set; }
    public DateOnly FechaInicio { get; set; }
    public Guid InventarioId { get; set; }
    public Guid EntradaGtqId { get; set; }
    public Guid EntradaUsdId { get; set; }
    public Guid SalidaId { get; set; }
    public Guid PositivoId { get; set; }
    public Guid NegativoId { get; set; }
    public Guid AperturaId { get; set; }
    public decimal ValorApertura { get; set; }
    public decimal ValorBase { get; set; }
    public string Usuario { get; set; } = "";
}
public sealed class AsientoInventario : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public string Origen { get; set; } = "";
    public Guid DocumentoId { get; set; }
    public Guid? AsientoId { get; set; }
    public decimal VariacionValor { get; set; }
    public decimal ImporteContable { get; set; }
    public decimal ValorBaseFinal { get; set; }
}
