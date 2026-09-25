namespace SistemaContable.Api.Models.Entities;

// Una misma referencia puede estar asignada a varias bodegas sin duplicar el artículo.
// Las existencias se incorporarán con los movimientos, no con el alta del artículo.
public sealed class ArticuloBodega
{
    public Guid EmpresaId { get; set; }
    public Guid ArticuloId { get; set; }
    public Guid BodegaId { get; set; }
}
