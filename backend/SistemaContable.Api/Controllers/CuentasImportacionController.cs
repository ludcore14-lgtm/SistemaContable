using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;
public sealed partial class CuentasContablesController
{
    [HttpPost("empresas/{empresaId:guid}/cuentas-contables/revisar-importacion"), RequestSizeLimit(2_000_000)]
    public Task<IActionResult> RevisarImportacion(Guid empresaId,CargaCatalogoRequest p,CancellationToken ct)=>Carga(empresaId,p,false,ct);
    [HttpPost("empresas/{empresaId:guid}/cuentas-contables/importar"), RequestSizeLimit(2_000_000)]
    public Task<IActionResult> Importar(Guid empresaId,CargaCatalogoRequest p,CancellationToken ct)=>Carga(empresaId,p,true,ct);
    async Task<IActionResult> Carga(Guid empresa,CargaCatalogoRequest p,bool guardar,CancellationToken ct){
      try{
        if(p.Filas==null||p.Filas.Any(f=>f==null||f.Any(v=>v.Value==null))||p.Filas.Length is <1 or >1000)throw new ArgumentException("Carga entre 1 y 1000 cuentas por archivo.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={"catalogo-cuentas-"+empresa},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Catálogo ocupado',1;",ct);
        if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new ArgumentException("Empresa inactiva.");
        var anteriores=await db.CuentasContables.Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Id).ToListAsync(ct);
        var huella=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{p.Filas,anteriores}))));
        var mapa=anteriores.ToDictionary(x=>x.Codigo,StringComparer.OrdinalIgnoreCase);var padres=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var nuevas=new List<CuentaContable>();var filas=new List<RevisionCarga>();var vistos=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string V(Dictionary<string,string> f,string k)=>f.GetValueOrDefault(k,"").Trim();
        for(int i=0;i<p.Filas.Length;i++){
          var f=p.Filas[i];var codigo=V(f,"codigo").ToUpperInvariant();var nombre=V(f,"nombre");var padre=V(f,"padre").ToUpperInvariant();var error="";var accion="Crear";
          if(codigo.Length is <1 or >30||nombre.Length is <1 or >200||padre.Length>30)error="Código obligatorio de hasta 30 caracteres y nombre de hasta 200.";
          if(!vistos.Add(codigo))error="Código repetido dentro del archivo.";
          if(!Enum.TryParse<TipoCuenta>(V(f,"tipo"),true,out var tipo)||!Enum.IsDefined(tipo)||int.TryParse(V(f,"tipo"),out _))error="Tipo: Activo, Pasivo, Patrimonio, Ingreso, Costo o Gasto.";
          if(mapa.TryGetValue(codigo,out var anterior)){
            var codigoPadre=anteriores.SingleOrDefault(x=>x.Id==anterior.CuentaPadreId)?.Codigo??"";
            if(anterior.Nombre!=nombre||anterior.Tipo!=tipo||!codigoPadre.Equals(padre,StringComparison.OrdinalIgnoreCase))error="El código ya existe con otros datos. No se sobrescribirá; revísalo individualmente.";
            accion="Conservar existente";
          }else if(error==""){var nueva=new CuentaContable{EmpresaId=empresa,Codigo=codigo,Nombre=nombre,Tipo=tipo};mapa.Add(codigo,nueva);nuevas.Add(nueva);padres.Add(codigo,padre);}
          filas.Add(new(i+2,codigo,nombre,accion,error));
        }
        foreach(var nueva in nuevas){var padre=padres[nueva.Codigo];var pos=filas.FindIndex(x=>x.Codigo==nueva.Codigo);var error="";
          if(padre!=""){
            if(!mapa.TryGetValue(padre,out var pcuenta)||!pcuenta.Activa)error="La cuenta padre no existe en el archivo o catálogo, o está inactiva.";
            else if(pcuenta.Tipo!=nueva.Tipo)error="El tipo debe coincidir con la cuenta padre.";
            else if(await db.DetallesAsiento.AnyAsync(x=>x.CuentaContableId==pcuenta.Id,ct))error="La cuenta padre ya tiene movimientos; no puede convertirse en agrupadora.";
            else nueva.CuentaPadreId=pcuenta.Id;
          }
          var ciclo=new HashSet<string>(StringComparer.OrdinalIgnoreCase){nueva.Codigo};var actual=padre;
          while(actual!=""&&padres.ContainsKey(actual)){if(!ciclo.Add(actual)){error="La jerarquía contiene un ciclo.";break;}actual=padres[actual];}
          if(error!="")filas[pos]=filas[pos] with{Error=error};
        }
        if(guardar){if(string.IsNullOrEmpty(p.Huella)||p.Huella!=huella)throw new InvalidOperationException("El catálogo cambió; revisa nuevamente el archivo.");if(filas.Any(x=>x.Error!=""))throw new ArgumentException("Corrige los errores antes de importar.");db.AddRange(nuevas);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);}
        return Ok(new{filas,huella,crear=nuevas.Count,guardado=guardar});
      }catch(ArgumentException e){return Problem(statusCode:400,detail:e.Message);}catch(InvalidOperationException e){return Problem(statusCode:409,detail:e.Message);}
    }
}

