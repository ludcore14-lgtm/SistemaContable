using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Compras;
namespace SistemaContable.Api.Controllers;
[ApiController][Route("api/empresas/{empresaId:guid}/notas-credito-compra")]
public sealed class NotasCreditoController(NotasCreditoService service):ControllerBase{
 [HttpGet("opciones")]public Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct)=>Ejecutar(()=>service.Opciones(empresaId,ct));
 [HttpGet("lineas/{facturaId:guid}")]public Task<IActionResult> Lineas(Guid empresaId,Guid facturaId,CancellationToken ct)=>Ejecutar(()=>service.Lineas(empresaId,facturaId,ct));
 [HttpGet]public Task<IActionResult> Historial(Guid empresaId,CancellationToken ct,int pagina=1)=>Ejecutar(()=>service.Historial(empresaId,pagina,ct));
 [HttpPost("vista-previa")]public Task<IActionResult> Revisar(Guid empresaId,NotaCreditoRequest p,CancellationToken ct)=>Procesar(empresaId,p,false,ct);
 [HttpPost]public Task<IActionResult> Registrar(Guid empresaId,NotaCreditoRequest p,CancellationToken ct)=>Procesar(empresaId,p,true,ct);
 Task<IActionResult> Procesar(Guid empresa,NotaCreditoRequest p,bool confirmar,CancellationToken ct)=>Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var usuario)?Ejecutar(()=>service.Procesar(empresa,usuario,p,confirmar,ct)):Task.FromResult<IActionResult>(Unauthorized());
 async Task<IActionResult> Ejecutar(Func<Task<object>> f){try{return Ok(await f());}catch(ArgumentException e){return Problem(statusCode:400,detail:e.Message);}catch(InvalidOperationException e){return Problem(statusCode:409,detail:e.Message);}}
}
