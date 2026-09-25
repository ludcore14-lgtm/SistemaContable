using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
public sealed record ProveedorRequest(
 [Required,MaxLength(200)] string Nombre,
 [MaxLength(40)] string? Identificacion, [Required] string MonedaPreferida,
 [MaxLength(200),EmailAddress] string? Correo, [MaxLength(40)] string? Telefono,
 [MaxLength(400)] string? Direccion, bool Activo = true, Guid? Version = null);
[ApiController]
[Route("api/empresas/{empresaId:guid}/proveedores")]
public sealed class ProveedoresController(ApplicationDbContext db) : ControllerBase
{
 [HttpGet]
 public async Task<IActionResult> Listar(Guid empresaId,CancellationToken ct) => Ok(await db.Proveedores.AsNoTracking().Where(x=>x.EmpresaId==empresaId).OrderBy(x=>x.Codigo).ToListAsync(ct));
 [HttpPost]
 public Task<IActionResult> Crear(Guid empresaId,ProveedorRequest input,CancellationToken ct)=>Guardar(empresaId,null,input,ct);
 [HttpPut("{id:guid}")]
 public Task<IActionResult> Editar(Guid empresaId,Guid id,ProveedorRequest input,CancellationToken ct)=>Guardar(empresaId,id,input,ct);
 private async Task<IActionResult> Guardar(Guid empresaId,Guid? id,ProveedorRequest p,CancellationToken ct)
 {
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
 var recurso="proveedores-"+empresaId;
 await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Proveedores ocupados', 1;",ct);
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresaId&&x.Activa,ct))return Problem(statusCode:409,detail:"La empresa no está activa.");
 if(p.MonedaPreferida is not ("GTQ" or "USD"))return Problem(statusCode:400,detail:"Selecciona GTQ o USD.");
 var nombre=System.Text.RegularExpressions.Regex.Replace(p.Nombre.Trim(), @"\s+", " ");
 if(nombre.Length==0)return Problem(statusCode:400,detail:"El nombre es obligatorio.");
 var row=id.HasValue?await db.Proveedores.SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresaId,ct):new Proveedor{EmpresaId=empresaId};
 if(row==null)return NotFound();
 if(id.HasValue&&p.Version!=row.Version)return Problem(statusCode:409,detail:"El proveedor cambió. Actualiza la lista antes de editar.");
 if(!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var usuarioId))return Unauthorized();
 var usuario=await db.Usuarios.Where(x=>x.Id==usuarioId).Select(x=>x.NombreUsuario).SingleAsync(ct);
 if(!id.HasValue){
 var numero=await db.Proveedores.CountAsync(x=>x.EmpresaId==empresaId,ct)+1;
 do { row.Codigo=$"PRV-{numero++:D6}"; } while(await db.Proveedores.AnyAsync(x=>x.EmpresaId==empresaId&&x.Codigo==row.Codigo,ct));
 }
 row.Nombre=nombre;row.Identificacion=Limpiar(p.Identificacion)?.ToUpperInvariant();
 row.MonedaPreferida=p.MonedaPreferida;row.Correo=Limpiar(p.Correo);row.Telefono=Limpiar(p.Telefono);row.Direccion=Limpiar(p.Direccion);row.Activo=p.Activo;
 row.Version=Guid.NewGuid();
 if(id.HasValue){row.UpdatedAtUtc=DateTimeOffset.UtcNow;row.ActualizadoPor=usuario;}
 else{row.CreadoPor=usuario;db.Proveedores.Add(row);}
 try{await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return id.HasValue?Ok(row):StatusCode(201,row);}
 catch(DbUpdateConcurrencyException){return Problem(statusCode:409,detail:"El proveedor cambió. Actualiza la lista antes de editar.");}
 catch(DbUpdateException e) when(e.InnerException is SqlException {Number:2601 or 2627}){return Problem(statusCode:409,detail:"Ya existe un proveedor con ese código, nombre o identificación en esta empresa.");}
 }
 private static string? Limpiar(string? s)=>string.IsNullOrWhiteSpace(s)?null:s.Trim();
}
