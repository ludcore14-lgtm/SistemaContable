namespace SistemaContable.Api.Models.Entities;

public sealed class LicenciaEmpresa
{
    public Guid EmpresaId { get; set; }
    public long Revision { get; set; }
    public string DocumentoJson { get; set; } = "";
    public DateTimeOffset InstaladaUtc { get; set; }
    public Guid InstaladaPor { get; set; }
}
