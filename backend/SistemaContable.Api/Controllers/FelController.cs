using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Services.Fel;
namespace SistemaContable.Api.Controllers;
[ApiController][Route("api/empresas/{empresaId:guid}/fel")]
public sealed class FelController(ApplicationDbContext db, ConexionFel conexion):ControllerBase {
    [HttpGet] public async Task<IActionResult> Consultar(Guid empresaId,CancellationToken ct)=>Ok(conexion.Vista(await conexion.LeerAsync(empresaId,ct)));
    [HttpPut] public async Task<IActionResult> Guardar(Guid empresaId,ConfiguracionFel p,CancellationToken ct) {
        if(!await db.Empresas.AnyAsync(e=>e.Id==empresaId&&e.Activa,ct))return Conflict(new{detail="Empresa inactiva."});
        var actor=User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub");var usuario=await db.Usuarios.Where(x=>x.Id==Guid.Parse(actor!)).Select(x=>x.NombreUsuario).SingleAsync(ct);
        return Ok(conexion.Vista(await conexion.GuardarAsync(empresaId,p,usuario,ct)));
    }
    [HttpGet("documentos")] public async Task<IActionResult> Documentos(Guid empresaId,CancellationToken ct) {
        var facturas=await db.PreparacionesFacturaVenta.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Estado=="PendienteFEL").OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new{x.Id,x.Numero,tipo="Factura"}).ToListAsync(ct);
        var notas=await db.NotasCreditoVenta.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Estado=="PendienteFEL").OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new{x.Id,x.Numero,tipo="NotaCredito"}).ToListAsync(ct);return Ok(facturas.Concat(notas));
    }
    [HttpPost("simular/{tipo}/{id:guid}")] public async Task<IActionResult> Simular(Guid empresaId,string tipo,Guid id,CancellationToken ct) {
        string? datos=null;string? numero=null;decimal total=0;
        if(tipo=="Factura"){var f=await db.PreparacionesFacturaVenta.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==id&&x.Estado=="PendienteFEL",ct);if(f!=null){datos=f.DatosJson;numero=f.Numero;total=f.Total;}}
        else if(tipo=="NotaCredito"){var n=await db.NotasCreditoVenta.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.Id==id&&x.Estado=="PendienteFEL",ct);if(n!=null){datos=n.DatosJson;numero=n.Numero;total=n.Total;}}
        else return BadRequest(new{detail="Tipo de documento no válido."});
        if(datos==null)return NotFound();
        var empresa=await db.Empresas.AsNoTracking().SingleAsync(x=>x.Id==empresaId,ct);var cfg=await conexion.LeerAsync(empresaId,ct);var pendientes=new List<string>();
        if(string.IsNullOrWhiteSpace(empresa.Nit))pendientes.Add("Completar NIT del emisor.");if(empresa.RegimenIva=="SinConfigurar")pendientes.Add("Configurar régimen fiscal.");
        if(cfg==null)pendientes.Add("Guardar configuración FEL por empresa.");else {if(string.IsNullOrWhiteSpace(cfg.Datos.Direccion)||string.IsNullOrWhiteSpace(cfg.Datos.Municipio)||string.IsNullOrWhiteSpace(cfg.Datos.Departamento)||string.IsNullOrWhiteSpace(cfg.Datos.CodigoPostal))pendientes.Add("Completar dirección fiscal del establecimiento.");if(string.IsNullOrWhiteSpace(cfg.Datos.Proveedor)||string.IsNullOrWhiteSpace(cfg.Datos.UrlBase))pendientes.Add("Definir proveedor y dirección de su servicio.");if(cfg.CredencialProtegida==null)pendientes.Add("Configurar credenciales del proveedor.");}
        pendientes.Add("Incorporar y validar el conector del proveedor elegido, sus reglas fiscales y sus esquemas XML/JSON.");
        return Ok(new{estado="SimulacionLocal",validezFiscal=false,enviado=false,uuid=(string?)null,numero,total,pendientes,claveOperacion=$"{empresaId:N}:{tipo}:{id:N}:certificacion:v1",mensaje="Revisión local. No certifica, no envía datos ni modifica el documento.",datos=JsonSerializer.Deserialize<JsonElement>(datos)});
    }
}
