using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services.Contabilidad;
namespace SistemaContable.Api.Controllers;
[MensajesActivos][ApiController][Route("api/empresas/{empresaId:guid}/activos-contabilidad")]
public sealed class ContabilidadActivosController(ActivosContablesService service):ControllerBase {
 Guid Usuario=>Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
 [HttpGet("opciones")]public async Task<IActionResult> Opciones(Guid empresaId,CancellationToken ct)=>Ok(await service.Opciones(empresaId,ct));
 [HttpGet("{id:guid}")]public async Task<IActionResult> Detalle(Guid empresaId,Guid id,CancellationToken ct)=>Ok(await service.Detalle(empresaId,id,ct));
 [HttpPost("{id:guid}/{tipo}/revisar")]public async Task<IActionResult> Revisar(Guid empresaId,Guid id,string tipo,OperacionActivoContableRequest p,CancellationToken ct)=>Ok(await service.Ejecutar(empresaId,Usuario,id,tipo,p,true,ct));
 [HttpPost("{id:guid}/{tipo}")]public async Task<IActionResult> Confirmar(Guid empresaId,Guid id,string tipo,OperacionActivoContableRequest p,CancellationToken ct)=>Ok(await service.Ejecutar(empresaId,Usuario,id,tipo,p,false,ct));
}
