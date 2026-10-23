using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.Services;

namespace SistemaContable.Api.Controllers;
[ApiController,Route("api/respaldos"),Authorize(Policy="SuperUsuario")]
public sealed class RespaldosController(IConfiguration config,ILogger<RespaldosController> log):ControllerBase{
    RespaldosService Servicio()=>new(config.GetConnectionString("DefaultConnection")!,Path.GetFullPath(config["Reportes:Directorio"]??"Reportes"),Path.GetFullPath(config["Respaldos:Directorio"]??"Respaldos"));
    [HttpGet]public IActionResult Listar(){Response.Headers.CacheControl="no-store";return Ok(Servicio().Listar());}
    [HttpPost]public async Task<IActionResult> Crear(CancellationToken ct){
        try{return Ok(await Servicio().Crear(ct));}catch(InvalidOperationException){return Conflict("Ya se está creando un respaldo. Espera y actualiza la lista.");}catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}catch(Exception e){log.LogError(e,"No se pudo crear respaldo");return Problem(statusCode:503,detail:"No se pudo crear el respaldo. Revisa espacio disponible y permisos del servicio SQL para escribir en la carpeta de respaldos. Código KNS-BKP-001.");}
    }
    [HttpPost("{id}/verificar")]public async Task<IActionResult> Verificar(string id,CancellationToken ct){try{var ruta=Servicio().Ruta(id);if(!System.IO.File.Exists(ruta))return NotFound();var m=await RespaldosService.VerificarArchivo(ruta,ct);return Ok(new{message="Integridad del paquete comprobada. Todos los archivos coinciden con el manifiesto.",archivos=m.Archivos.Count});}catch(ArgumentException){return BadRequest("El respaldo está incompleto o su integridad no coincide. Código KNS-BKP-002.");}catch(System.IO.InvalidDataException){return BadRequest("No se pudo leer el paquete. Código KNS-BKP-002.");}}
    [HttpGet("{id}/descargar")]public IActionResult Descargar(string id){try{var ruta=Servicio().Ruta(id);if(!System.IO.File.Exists(ruta))return NotFound();Response.Headers.CacheControl="no-store";return PhysicalFile(ruta,"application/zip",id);}catch(ArgumentException){return BadRequest("Respaldo inválido.");}}
}
