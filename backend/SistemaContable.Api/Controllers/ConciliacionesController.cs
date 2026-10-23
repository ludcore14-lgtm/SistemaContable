using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Services.Contabilidad;
namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/conciliaciones-bancarias")]
public sealed class ConciliacionesController(ConciliacionesService service):ControllerBase
{
    [HttpGet("opciones")] public Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct)=>Ejecutar(()=>service.Opciones(empresaId,ct));
    [HttpGet("bancos")] public Task<IActionResult> Bancos(Guid empresaId,CancellationToken ct)=>Ejecutar(()=>service.Bancos(empresaId,ct));
    [HttpGet("libro")] public Task<IActionResult> Libro(Guid empresaId,Guid bancoId,DateOnly hasta,CancellationToken ct,Guid? id=null)=>Ejecutar(()=>service.ConsultarLibro(empresaId,bancoId,hasta,id,ct));
    [HttpGet] public Task<IActionResult> Historial(Guid empresaId,CancellationToken ct,int pagina=1)=>Ejecutar(()=>service.Historial(empresaId,pagina,ct));
    [HttpGet("{id:guid}")] public Task<IActionResult> Detalle(Guid empresaId,Guid id,CancellationToken ct)=>Ejecutar(()=>service.Detalle(empresaId,id,ct));
    [HttpPost("bancos/vista-previa")] public Task<IActionResult> RevisarBanco(Guid empresaId,CuentaBancariaRequest p,CancellationToken ct)=>Usuario(u=>service.Banco(empresaId,u,p,false,ct));
    [HttpPost("bancos")] public Task<IActionResult> RegistrarBanco(Guid empresaId,CuentaBancariaRequest p,CancellationToken ct)=>Usuario(u=>service.Banco(empresaId,u,p,true,ct));
    [HttpPost("guardar/vista-previa")] public Task<IActionResult> RevisarGuardar(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Guardar",false,ct);
    [HttpPost("guardar")] public Task<IActionResult> Guardar(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Guardar",true,ct);
    [HttpPost("cerrar/vista-previa")] public Task<IActionResult> RevisarCerrar(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Cerrar",false,ct);
    [HttpPost("cerrar")] public Task<IActionResult> Cerrar(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Cerrar",true,ct);
    [HttpPost("reabrir/vista-previa")] public Task<IActionResult> RevisarReabrir(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Reabrir",false,ct);
    [HttpPost("reabrir")] public Task<IActionResult> Reabrir(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Reabrir",true,ct);
    [HttpPost("descartar/vista-previa")] public Task<IActionResult> RevisarDescartar(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Descartar",false,ct);
    [HttpPost("descartar")] public Task<IActionResult> Descartar(Guid empresaId,ConciliacionRequest p,CancellationToken ct)=>Operacion(empresaId,p,"Descartar",true,ct);
    Task<IActionResult> Operacion(Guid empresa,ConciliacionRequest p,string accion,bool confirmar,CancellationToken ct){p.Accion=accion;return Usuario(u=>service.Ejecutar(empresa,u,p,confirmar,ct));}
    Task<IActionResult> Usuario(Func<Guid,Task<object>> f)=>Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var u)?Ejecutar(()=>f(u)):Task.FromResult<IActionResult>(Unauthorized());
    async Task<IActionResult> Ejecutar(Func<Task<object>> f) {try{return Ok(await f());}catch(ArgumentException e){return Problem(statusCode:400,detail:e.Message);}catch(InvalidOperationException e){return Problem(statusCode:409,detail:e.Message);}}
}
