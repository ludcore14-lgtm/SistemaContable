using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
[ApiController][Route("api/empresas/{empresaId:guid}/configuracion-contable-ventas")]
public sealed class ConfiguracionVentasController(ApplicationDbContext db):ControllerBase {
 [HttpGet]public async Task<IActionResult> Consultar(Guid empresaId,CancellationToken ct)=>Ok(new{configuracion=await CobrosVentaController.DetectarConfiguracion(db,empresaId,ct),cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Activa&&!db.CuentasContables.Any(h=>h.CuentaPadreId==x.Id)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Tipo}).ToListAsync(ct)});
 [HttpPost]public Task<IActionResult> Guardar(Guid empresaId,ConfiguracionVentaContable p,CancellationToken ct)=>new CobrosVentaController(db){ControllerContext=ControllerContext}.Configurar(empresaId,p,ct);
}
