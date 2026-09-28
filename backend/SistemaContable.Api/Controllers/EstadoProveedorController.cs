using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Compras;
namespace SistemaContable.Api.Controllers;
[ApiController]
[Route("api/empresas/{empresaId:guid}/estado-proveedor")]
public sealed class EstadoProveedorController(EstadoProveedorService service):ControllerBase {
 [HttpGet("opciones")] public async Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct)=>Ok(await service.Opciones(empresaId,ct));
 [HttpGet] public async Task<IActionResult> Consultar(Guid empresaId,Guid proveedorId,DateOnly desde,DateOnly hasta,string moneda,CancellationToken ct){try{return Ok(await service.Consultar(empresaId,proveedorId,desde,hasta,moneda,ct));}catch(ArgumentException e){return Problem(statusCode:400,detail:e.Message);}catch(InvalidOperationException e){return Problem(statusCode:409,detail:e.Message);}}
}
