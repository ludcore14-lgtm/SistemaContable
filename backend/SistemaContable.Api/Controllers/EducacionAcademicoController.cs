using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Educacion;
namespace SistemaContable.Api.Controllers;

public sealed record PeriodoEducacionRequest(Guid CarreraId,string Nombre,string Tipo,DateOnly Inicio,DateOnly Fin,decimal Mensualidad,decimal Inscripcion,decimal Graduacion,string Cursos,Guid? Version=null);
public sealed partial class EducacionController
{
    [HttpGet("periodos")]
    public async Task<IActionResult> Periodos(Guid empresaId,CancellationToken ct)=>Ok(await db.Set<EduPeriodo>().AsNoTracking().Where(x=>x.EmpresaId==empresaId).OrderByDescending(x=>x.Inicio).ThenBy(x=>x.Nombre).ToListAsync(ct));
    [HttpPost("periodos")]
    public Task<IActionResult> CrearPeriodo(Guid empresaId,PeriodoEducacionRequest p,CancellationToken ct)=>Ejecutar(async()=>await GuardarPeriodo(empresaId,null,p,ct));
    [HttpPut("periodos/{id:guid}")]
    public Task<IActionResult> EditarPeriodo(Guid empresaId,Guid id,PeriodoEducacionRequest p,CancellationToken ct)=>Ejecutar(async()=>await GuardarPeriodo(empresaId,id,p,ct));
    async Task<EduPeriodo> GuardarPeriodo(Guid empresa,Guid? id,PeriodoEducacionRequest p,CancellationToken ct){
        if(string.IsNullOrWhiteSpace(p.Nombre)||p.Nombre.Length>120||p.Tipo is not ("Semestre" or "Trimestre" or "Anual" or "Otro")||p.Inicio>p.Fin||p.Fin.DayNumber-p.Inicio.DayNumber>366||p.Inicio.Year<2000||!Dinero(p.Mensualidad)||p.Mensualidad==0||!Dinero(p.Inscripcion)||!Dinero(p.Graduacion)||p.Cursos==null||p.Cursos.Length>8000)throw new ArgumentException("Revisa nombre, fechas, tarifas y cursos del período (máximo un año).");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Lock(empresa,ct);
        if(!await db.Set<EduCarrera>().AnyAsync(x=>x.EmpresaId==empresa&&x.Id==p.CarreraId&&x.Activa,ct))throw new ArgumentException("Selecciona una carrera activa de esta empresa.");
        if(await db.Set<EduPeriodo>().AnyAsync(x=>x.EmpresaId==empresa&&x.CarreraId==p.CarreraId&&x.Nombre==p.Nombre.Trim()&&x.Id!=id,ct))throw new ArgumentException("Ya existe ese período en la carrera.");
        var e=id==null?new EduPeriodo{EmpresaId=empresa}:await db.Set<EduPeriodo>().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new ArgumentException("Período inexistente.");
        if(id!=null&&e.Version!=p.Version)throw new InvalidOperationException("El período cambió; actualiza antes de editarlo.");
        if(id!=null&&(e.CarreraId!=p.CarreraId||e.Inicio!=p.Inicio||e.Fin!=p.Fin)&& (await db.Set<EduCargo>().AnyAsync(x=>x.EmpresaId==empresa&&x.PeriodoId==id,ct)||await db.Set<EduEstudiante>().AnyAsync(x=>x.EmpresaId==empresa&&x.PeriodoId==id,ct)))throw new ArgumentException("Un período con estudiantes o cargos conserva su carrera y fechas. Crea otro período.");
        e.CarreraId=p.CarreraId;e.Nombre=p.Nombre.Trim();e.Tipo=p.Tipo;e.Inicio=p.Inicio;e.Fin=p.Fin;e.Mensualidad=p.Mensualidad;e.Inscripcion=p.Inscripcion;e.Graduacion=p.Graduacion;e.Cursos=p.Cursos.Trim();e.Version=Guid.NewGuid();
        if(id==null)db.Add(e);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return e;
    }
    [HttpGet("solvencias")]
    public async Task<IActionResult> Solvencias(Guid empresaId,CancellationToken ct,string? buscar=null){
        var q=db.Set<EduEstudiante>().AsNoTracking().Where(x=>x.EmpresaId==empresaId);
        if(!string.IsNullOrWhiteSpace(buscar))q=q.Where(x=>x.Nombre.Contains(buscar)||x.Codigo.Contains(buscar));
        var estudiantes=await q.OrderBy(x=>x.Nombre).Take(500).ToListAsync(ct);var ids=estudiantes.Select(x=>x.Id).ToArray();
        var cargos=await db.Set<EduCargo>().AsNoTracking().Where(x=>x.EmpresaId==empresaId&&ids.Contains(x.EstudianteId)&&!x.Anulado).ToListAsync(ct);
        var pagos=await db.Set<EduPago>().AsNoTracking().Where(x=>x.EmpresaId==empresaId&&!x.Anulado&&db.Set<EduCargo>().Any(c=>c.EmpresaId==empresaId&&c.Id==x.CargoId&&ids.Contains(c.EstudianteId))).ToListAsync(ct);
        return Ok(estudiantes.Select(e=>new{estudiante=e,solvencia=SolvenciaEducacion.Calcular(cargos.Where(c=>c.EstudianteId==e.Id),pagos,Hoy)}));
    }
}
