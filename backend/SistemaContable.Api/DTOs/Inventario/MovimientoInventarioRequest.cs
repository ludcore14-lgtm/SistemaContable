using System.ComponentModel.DataAnnotations;

namespace SistemaContable.Api.DTOs.Inventario;

public sealed class MovimientoInventarioRequest
{
    public bool UsarUltimoCosto { get; set; }
    public CostoInventarioInput? Costo { get; set; }
    public Guid SolicitudId { get; set; }
    [Required, RegularExpression("^(Entrada|Salida|Traslado)$")]
    public string Tipo { get; set; } = "";
    public Guid ArticuloId { get; set; }
    public Guid? BodegaOrigenId { get; set; }
    public Guid? BodegaDestinoId { get; set; }
    [Range(typeof(decimal), "0.0001", "999999999.9999")]
    public decimal Cantidad { get; set; }
    [Required, MaxLength(300)] public string Motivo { get; set; } = "";
    [MaxLength(100)] public string? Referencia { get; set; }
}
