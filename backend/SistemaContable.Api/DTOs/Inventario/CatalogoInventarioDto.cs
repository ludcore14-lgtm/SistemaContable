using System.ComponentModel.DataAnnotations;

namespace SistemaContable.Api.DTOs.Inventario;

public class CatalogoInventarioRequest
{
    [StringLength(30, ErrorMessage = "El código admite hasta 30 caracteres.")]
    [RegularExpression(@"^[a-zA-Z0-9][a-zA-Z0-9._-]*$", ErrorMessage = "Usa letras, números, punto, guion o guion bajo en el código, sin espacios.")]
    public required string Codigo { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre admite hasta 200 caracteres.")]
    public required string Nombre { get; set; }

    public Guid? UnidadMedidaId { get; set; }
    public Guid? BodegaPredeterminadaId { get; set; }
    public string? TipoProducto { get; set; }
    public Guid? TipoArticuloId { get; set; }
    public string? PrecioVentaGTQ { get; set; }
    public string? PrecioVentaUSD { get; set; }
    public bool? PermiteDecimales { get; set; }
    public string? ImagenDataUrl { get; set; }
    public bool TiendaVisible { get; set; }
}

public sealed record CatalogoInventarioResponse(Guid Id, Guid EmpresaId, string Tipo,
    string Codigo, string Nombre, bool Activo,
    Guid? UnidadMedidaId,
    Guid? BodegaPredeterminadaId,
    string? TipoProducto,
    bool? PermiteDecimales,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc, string? PrecioVentaGTQ = null, string? PrecioVentaUSD = null,Guid? TipoArticuloId=null, string? ImagenDataUrl=null, bool TiendaVisible=false);
