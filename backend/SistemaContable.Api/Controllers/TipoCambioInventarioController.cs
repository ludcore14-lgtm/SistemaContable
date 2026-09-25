using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;
[ApiController]
[Route("api/empresas/{empresaId:guid}/inventario-tipo-cambio")]
public sealed class TipoCambioInventarioController(TipoCambioBanguatService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Consultar(Guid empresaId, CancellationToken ct)
    {
        try { return Ok(await service.ConsultarAsync(ct)); }
        catch (InvalidOperationException e) { return Problem(statusCode: 503, detail: e.Message); }
        catch (Exception e) when (e is HttpRequestException or System.Xml.XmlException || e is OperationCanceledException && !ct.IsCancellationRequested)
        { return Problem(statusCode: 503, detail: "No se pudo consultar al Banco de Guatemala. Puedes ingresar el tipo de cambio documentado manualmente."); }
    }
}
