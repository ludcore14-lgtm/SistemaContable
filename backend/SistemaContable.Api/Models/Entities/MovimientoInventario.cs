namespace SistemaContable.Api.Models.Entities;

// Registro confirmado: se conserva y se corrige mediante un movimiento compensatorio.
public sealed class MovimientoInventario : AuditableEntity
{
    public long Numero { get; set; }
    public Guid EmpresaId { get; set; }
    public Guid SolicitudId { get; set; }
    public string Tipo { get; set; } = "";
    public bool EsAjuste { get; set; } = false;
    public Guid ArticuloId { get; set; }
    public Guid? BodegaOrigenId { get; set; }
    public Guid? BodegaDestinoId { get; set; }
    public decimal Cantidad { get; set; }
    public decimal? SaldoOrigen { get; set; }
    public decimal? SaldoDestino { get; set; }
    public string Motivo { get; set; } = "";
    public string Referencia { get; set; } = "";
    public Guid UsuarioId { get; set; }
    public string UsuarioNombre { get; set; } = "";
}

public sealed class ExistenciaInventario
{
    public Guid EmpresaId { get; set; }
    public Guid ArticuloId { get; set; }
    public Guid BodegaId { get; set; }
    public decimal Cantidad { get; set; }
}
