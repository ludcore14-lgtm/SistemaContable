using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class LicenciasService(ApplicationDbContext db, IConfiguration config)
{
    public async Task<ContratoLicencia?> Leer(Guid empresa, CancellationToken ct)
    {
        var registro = await db.LicenciasEmpresa.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresa, ct);
        if (registro == null) return null; // Existing installations remain unrestricted until their first signed activation.
        if (registro.Revision == 0) throw new ArgumentException("Esta empresa requiere activar su propia licencia.");
        try
        {
            var sobre = JsonSerializer.Deserialize<LicenciaFirmada>(registro.DocumentoJson, PoliticaLicencia.Json)!;
            var contrato = PoliticaLicencia.Verificar(sobre, config["Licencias:ClavePublicaPem"]);
            if (contrato.EmpresaId != empresa || contrato.Revision != registro.Revision) throw new ArgumentException("La licencia no corresponde a esta empresa.");
            return contrato;
        }
        catch (ArgumentException) { throw; }
        catch (Exception e) when (e is JsonException or NullReferenceException) { throw new ArgumentException("No se pudo validar la licencia instalada."); }
    }
    public async Task<bool> Permite(Guid empresa, string codigo, CancellationToken ct)
    {
        var c = await Leer(empresa, ct);
        return c == null || PoliticaLicencia.Permite(c, PoliticaLicencia.ModuloPermiso(codigo));
    }
}
