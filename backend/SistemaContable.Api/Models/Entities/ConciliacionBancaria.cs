namespace SistemaContable.Api.Models.Entities;

public sealed class CuentaBancaria : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid CuentaContableId { get; set; }
    public required string Banco { get; set; }
    public required string Alias { get; set; }
    public string Moneda { get; set; } = "GTQ";
    public Guid SolicitudId { get; set; }
    public required string HuellaSolicitud { get; set; }
    public required string Usuario { get; set; }
}

// El extracto y las agrupaciones son un documento versionado; cada evento conserva su versión.
public sealed class ConciliacionBancaria : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid CuentaBancariaId { get; set; }
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
    public decimal SaldoInicial { get; set; }
    public decimal SaldoFinal { get; set; }
    public int Version { get; set; }
    public bool Cerrada { get; set; }
    public bool Descartada { get; set; }
    public required string DocumentoJson { get; set; }
    public string? HuellaLibroCierre { get; set; }
    public string? ReporteCierreJson { get; set; }
    public required string Usuario { get; set; }
}

public sealed class EventoConciliacion : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public Guid ConciliacionId { get; set; }
    public Guid SolicitudId { get; set; }
    public int Version { get; set; }
    public required string Accion { get; set; }
    public required string Motivo { get; set; }
    public required string Usuario { get; set; }
    public required string HuellaSolicitud { get; set; }
    public required string DocumentoJson { get; set; }
    public required string ResultadoJson { get; set; }
}

public sealed class ReservaConciliacion
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid EmpresaId { get; set; }
    public Guid ConciliacionId { get; set; }
    public Guid DetalleAsientoId { get; set; }
}
