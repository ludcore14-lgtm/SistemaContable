using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Compras;
namespace SistemaContable.Api.Controllers;
[ApiController]
[Route("api/empresas/{empresaId:guid}/pagos-proveedor")]
public sealed class PagosProveedorController(PagosProveedorService service):ControllerBase {
 [HttpGet("opciones")] public Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct)=>Ejecutar(()=>service.Opciones(empresaId,ct));
 [HttpGet] public Task<IActionResult> Historial(Guid empresaId,CancellationToken ct,int pagina=1)=>Ejecutar(()=>service.Historial(empresaId,pagina,ct));
 [HttpPost("vista-previa")] public Task<IActionResult> VistaPrevia(Guid empresaId,PagoProveedorRequest input,CancellationToken ct)=>Procesar(empresaId,input,false,ct);
 [HttpPost] public Task<IActionResult> Registrar(Guid empresaId,PagoProveedorRequest input,CancellationToken ct)=>Procesar(empresaId,input,true,ct);
 private Task<IActionResult> Procesar(Guid empresaId,PagoProveedorRequest p,bool confirmar,CancellationToken ct)=>!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var id)?Task.FromResult<IActionResult>(Unauthorized()):Ejecutar(()=>service.Procesar(empresaId,id,p,confirmar,ct));
 private async Task<IActionResult> Ejecutar(Func<Task<object>> f){try{return Ok(await f());}catch(ArgumentException e){return Problem(statusCode:400,detail:e.Message);}catch(InvalidOperationException e){return Problem(statusCode:409,detail:e.Message);}catch(KeyNotFoundException e){return Problem(statusCode:404,detail:e.Message);}}
}
