namespace SistemaContable.Api.Models.Entities;
public sealed class DocumentoVenta : AuditableEntity
{
 public Guid EmpresaId { get; set; }
 public Guid ClienteId { get; set; }
 public string Tipo { get; set; } = "Cotizacion";
 public string Numero { get; set; } = "";
 public string Estado { get; set; } = "Borrador";
 public DateOnly Fecha { get; set; }
 public DateOnly? VigenciaHasta { get; set; }
 public Guid? CotizacionOrigenId { get; set; }
 public string? CotizacionOrigenNumero { get; set; }
 public string DatosJson { get; set; } = "{}";
 public string AuditoriaJson { get; set; } = "[]";
 public decimal Total { get; set; }
 public Guid Version { get; set; } = Guid.NewGuid();
}
