using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
namespace SistemaContable.Api.Services.Inventario;
public sealed record DatosActivoInventario(decimal Existencias,int Registrados,decimal Disponibles,decimal? CostoGtq,string Ubicacion,string Mensaje);
public static class DisponibilidadActivos {
 public static async Task<DatosActivoInventario> Consultar(ApplicationDbContext db,Guid empresa,Guid articulo,CancellationToken ct){
 var cantidad=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==articulo).SumAsync(x=>(decimal?)x.Cantidad,ct)??0;
 var registrados=await db.ActivosFijos.CountAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==articulo&&!x.Baja&&!db.ContabilidadesActivos.Any(c=>c.ActivoId==x.Id),ct);
 var v=await db.ValoracionesInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==articulo,ct);
 var defecto=await db.Articulos.Where(x=>x.EmpresaId==empresa&&x.Id==articulo).Select(x=>x.BodegaPredeterminadaId).SingleAsync(ct);
 var ubicacion=await db.Bodegas.Where(x=>x.EmpresaId==empresa&&x.Id==defecto).Select(x=>x.Nombre).FirstOrDefaultAsync(ct)??"Sin bodega predeterminada";
 decimal? costo=v!=null&&v.CantidadValorada==cantidad&&cantidad>0?decimal.Round(v.ValorTotal/cantidad,2,MidpointRounding.AwayFromZero):null;
 var mensaje=cantidad<1?"No hay existencias de este artículo. Registra una entrada de compra o una carga inicial antes de registrar o asignar el equipo.":v==null?"El artículo tiene existencias sin costo. Registra su costo en Inventarios → Costos y valoración.":v.CantidadValorada!=cantidad?"Las existencias y la valoración no coinciden. Revisa Costos y valoración antes de continuar.":"";
 return new(cantidad,registrados,Math.Max(0,cantidad-registrados),costo,ubicacion,mensaje);
 }
}
