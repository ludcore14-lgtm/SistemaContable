namespace SistemaContable.Api.Models.Entities;
public sealed class Cliente : AuditableEntity
{
 public Guid EmpresaId { get; set; }
 public string Codigo { get; set; } = "";
 public string Nombre { get; set; } = "";
 public string TipoCliente { get; set; } = "SinClasificar";
 public string? PrimerNombre { get; set; }
 public string? SegundoNombre { get; set; }
 public string? PrimerApellido { get; set; }
 public string? SegundoApellido { get; set; }
 public string? TipoIdentificacion { get; set; }
 public string? NumeroIdentificacion { get; set; }
 public string? Identificacion { get; set; }
 public string MonedaPreferida { get; set; } = "GTQ";
 public string? Correo { get; set; }
 public string? Telefono { get; set; }
 public string? Direccion { get; set; }
 public string? DireccionEntrega { get; set; }
 public string CondicionPago { get; set; } = "Contado";
 public int DiasCredito { get; set; }
 public decimal LimiteCredito { get; set; }
 public bool Activo { get; set; } = true;
 public Guid Version { get; set; } = Guid.NewGuid();
 public string CreadoPor { get; set; } = "";
 public string? ActualizadoPor { get; set; }
}
