using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;

public sealed record CargaCatalogoRequest(Dictionary<string,string>[] Filas, string? Huella = null);
public sealed record RevisionCarga(int Fila, string Codigo, string Nombre, string Accion, string Error);

public sealed partial class EducacionController
{
    [HttpPost("estudiantes/revisar-importacion"), RequestSizeLimit(2_000_000)]
    public Task<IActionResult> RevisarEstudiantes(Guid empresaId, CargaCatalogoRequest p, CancellationToken ct) => Ejecutar(async()=>await CargarEstudiantes(empresaId,p,false,ct));
    [HttpPost("estudiantes/importar"), RequestSizeLimit(2_000_000)]
    public Task<IActionResult> ImportarEstudiantes(Guid empresaId, CargaCatalogoRequest p, CancellationToken ct) => Ejecutar(async()=>await CargarEstudiantes(empresaId,p,true,ct));
    async Task<object> CargarEstudiantes(Guid empresa, CargaCatalogoRequest p, bool guardar, CancellationToken ct)
    {
        if(p.Filas==null||p.Filas.Any(f=>f==null||f.Any(v=>v.Value==null))||p.Filas.Length is <1 or >500)throw new ArgumentException("Carga de 1 a 500 estudiantes por archivo.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);await Lock(empresa,ct);
        var existentes=await db.Set<EduEstudiante>().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Id).ToListAsync(ct);
        var carreras=await db.Set<EduCarrera>().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Id).ToListAsync(ct);
        var periodos=await db.Set<EduPeriodo>().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Id).ToListAsync(ct);
        var huella=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{p.Filas,existentes,carreras,periodos}))));
        var revisiones=new List<RevisionCarga>();var nuevos=new List<EduEstudiante>();var codigos=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string V(Dictionary<string,string> f,string k)=>f.GetValueOrDefault(k,"").Trim();
        for(int i=0;i<p.Filas.Length;i++){
            var f=p.Filas[i];var codigo=V(f,"carnet");var nombre=V(f,"nombre");var error="";var accion="Crear";
            try{
                if(!codigos.Add(codigo))throw new ArgumentException("Carnet repetido dentro del archivo.");
                var carreraCodigo=V(f,"carrera");var carrera=carreraCodigo==""?null:carreras.SingleOrDefault(x=>x.Codigo.Equals(carreraCodigo,StringComparison.OrdinalIgnoreCase));
                if(carreraCodigo!=""&&carrera==null)throw new ArgumentException("Código de carrera inexistente.");
                var periodoNombre=V(f,"periodo");var periodo=periodoNombre==""?null:periodos.SingleOrDefault(x=>x.CarreraId==carrera?.Id&&x.Nombre.Equals(periodoNombre,StringComparison.OrdinalIgnoreCase));
                if(periodoNombre!=""&&periodo==null)throw new ArgumentException("Período no encontrado en la carrera.");
                var dto=new EstudianteEducacionRequest(codigo,nombre,V(f,"programa"),V(f,"correo"),V(f,"telefono"),true,V(f,"recordatorios").Equals("SI",StringComparison.OrdinalIgnoreCase),carrera?.Id,periodo?.Id);
                ValidarEstudiante(dto);var anterior=existentes.SingleOrDefault(x=>x.Codigo.Equals(codigo,StringComparison.OrdinalIgnoreCase));
                if(anterior!=null){if(anterior.Nombre!=nombre)throw new ArgumentException("El carnet ya existe con otro nombre. Revísalo individualmente.");accion="Conservar existente";}
                else {var nuevo=new EduEstudiante{EmpresaId=empresa};await Aplicar(nuevo,dto,ct);nuevos.Add(nuevo);}
            }catch(ArgumentException e){error=e.Message;}catch(InvalidOperationException){error="Carrera o período ambiguo; revisa el catálogo.";}
            revisiones.Add(new(i+2,codigo,nombre,accion,error));
        }
        if(guardar){if(string.IsNullOrEmpty(p.Huella)||p.Huella!=huella)throw new InvalidOperationException("Los datos cambiaron. Revisa el archivo nuevamente.");if(revisiones.Any(x=>x.Error!=""))throw new ArgumentException("Corrige todos los errores antes de importar.");db.AddRange(nuevos);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);}
        return new{filas=revisiones,huella,crear=nuevos.Count,guardado=guardar};
    }
}

