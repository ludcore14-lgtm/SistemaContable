namespace SistemaContable.Api.Models.Entities;
public sealed class Proveedor : AuditableEntity
{
 public Guid EmpresaId { get; set; }
 public string Codigo { get; set; } = "";
 public string Nombre { get; set; } = "";
 public string? Identificacion { get; set; }
 public string MonedaPreferida { get; set; } = "GTQ";
 public string? Correo { get; set; }
 public string? Telefono { get; set; }
 public string? Direccion { get; set; }
 public bool Activo { get; set; } = true;
 public Guid Version { get; set; } = Guid.NewGuid();
 public string CreadoPor { get; set; } = "";
 public string? ActualizadoPor { get; set; }
}
