namespace SistemaContable.Api.Models.Entities;

// Campos compartidos en código; cada entidad concreta tiene su propia tabla.
public abstract class RegistroInventario : AuditableEntity
{
    public Guid EmpresaId { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; } = true;
}
