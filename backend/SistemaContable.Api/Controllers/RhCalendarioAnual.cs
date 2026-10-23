using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Rh;
namespace SistemaContable.Api.Controllers;
public sealed partial class RhController{
 [HttpGet("calendario"),RhAcceso("rh.asistencia.ver","rh.organizacion.ver")]
 public async Task<IActionResult> CalendarioAnualRh(Guid empresaId,int anio,CancellationToken ct){if(anio<2000||anio>2100)throw new ArgumentException("Selecciona un año entre 2000 y 2100.");var propios=await db.Set<RhFeriado>().AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Fecha.Year==anio).ToListAsync(ct);var dias=RhCalendario.Calendario(anio,anio,propios);var fuente=await RhCalendarioExterno.Consultar(anio,ct);return Ok(new{anio,dias=dias.OrderBy(x=>x.Fecha).Select(x=>new{x.Fecha,x.Nombre,x.Fraccion,origen=propios.Any(p=>p.Fecha==x.Fecha)?"Excepción local":"Nacional automático"}),fuente=new{nombre="Nager.Date · Guatemala",url="https://date.nager.at",fuente.Disponible,fuente.ConsultadoUtc,fuente.Mensaje},diferencias=fuente.Dias.Where(x=>!dias.Any(d=>d.Fecha==x.Date)).Select(x=>new{fecha=x.Date,nombre=x.LocalName,estado="Referencia externa: requiere validación; no aplicada al saldo"})});}
}
