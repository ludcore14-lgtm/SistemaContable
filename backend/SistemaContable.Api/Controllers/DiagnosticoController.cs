using System.Diagnostics;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;

namespace SistemaContable.Api.Controllers;

[ApiController, Route("api/diagnostico"), Authorize(Policy="SuperUsuario")]
public sealed class DiagnosticoController(ApplicationDbContext db,IConfiguration config):ControllerBase {
    [HttpGet]
    public async Task<IActionResult> Consultar(CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        var reloj=Stopwatch.StartNew();var conectado=false;
        using var limite=CancellationTokenSource.CreateLinkedTokenSource(ct);limite.CancelAfter(TimeSpan.FromSeconds(5));
        try{await db.Database.ExecuteSqlRawAsync("SELECT 1",limite.Token);conectado=true;}
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
        catch { /* Nunca devolver detalles del proveedor, servidor ni credenciales. */ }
        var ms=reloj.ElapsedMilliseconds;var formatos=false;
        try{var root=Path.GetFullPath(config["Reportes:Directorio"]??"Reportes");formatos=System.IO.File.Exists(Path.Combine(root,"Plantillas","BaseVertical.frx"))&&System.IO.File.Exists(Path.Combine(root,"Plantillas","BaseHorizontal.frx"));}catch{ }
        var codigo=!conectado?"KNS-DIAG-DB-001":!formatos?"KNS-DIAG-FRX-001":"KNS-DIAG-OK";
        var version=typeof(DiagnosticoController).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion??"Sin identificar";
        return Ok(new{fechaUtc=DateTimeOffset.UtcNow,versionApi=version,codigo,referencia=Guid.NewGuid().ToString("N")[..12],servicios=new[]{
            new{nombre="Servidor de KENSEI",estado="Disponible",detalle="El servidor respondió a esta revisión."},
            new{nombre="Base de datos",estado=conectado?"Disponible":"No disponible",detalle=conectado?$"Consulta de conexión completada en {ms} ms.":"No se pudo comprobar la conexión. Revisa que el motor de base de datos esté iniciado."},
            new{nombre="Plantillas de reportes",estado=formatos?"Disponibles":"Revisar",detalle=formatos?"Se encontraron las plantillas base vertical y horizontal.":"No se encontraron todas las plantillas base. Revisa la instalación de reportes."}
        }});
    }
}
