namespace SistemaContable.Api.Models.Entities;

public sealed class Empresa : AuditableEntity
{
    public required string Nombre { get; set; }
    public string CodigoInstitucion { get; set; } = "";
    public string? Nit { get; set; }
    public string RegimenIva { get; set; } = "SinConfigurar";
    public bool Activa { get; set; } = true;
}
