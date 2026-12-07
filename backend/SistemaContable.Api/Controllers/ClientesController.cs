using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Controllers;
public sealed record ClienteRequest(
 [MaxLength(200)] string? Nombre,
 [MaxLength(40)] string? Identificacion, [Required] string MonedaPreferida,
 [MaxLength(200),EmailAddress] string? Correo, [MaxLength(40)] string? Telefono,
 [MaxLength(400)] string? Direccion, bool Activo = true, Guid? Version = null,
 [MaxLength(400)] string? DireccionEntrega = null, string CondicionPago = "Contado", int DiasCredito = 0, decimal LimiteCredito = 0,
 string TipoCliente = "SinClasificar", [MaxLength(50)] string? PrimerNombre = null, [MaxLength(50)] string? SegundoNombre = null,
 [MaxLength(50)] string? PrimerApellido = null, [MaxLength(50)] string? SegundoApellido = null,
 [MaxLength(15)] string? TipoIdentificacion = null, [MaxLength(40)] string? NumeroIdentificacion = null);
public sealed record BusquedaClienteCampos(string? Codigo,string? PrimerNombre,string? SegundoNombre,string? PrimerApellido,string? SegundoApellido,string? Nombre,string? Identificacion,string? NumeroIdentificacion);
[ApiController]
[Route("api/empresas/{empresaId:guid}/clientes")]
public sealed class ClientesController(ApplicationDbContext db) : ControllerBase
{
 [HttpGet]
 public async Task<IActionResult> Listar(Guid empresaId,CancellationToken ct) => Ok(await db.Clientes.AsNoTracking().Where(x=>x.EmpresaId==empresaId).OrderBy(x=>x.Codigo).ToListAsync(ct));
 [HttpGet("buscar")]
 public async Task<IActionResult> Buscar(Guid empresaId,string? texto,CancellationToken ct){
 var termino=(texto??"").Trim();if(termino.Length<2)return Ok(Array.Empty<object>());if(termino.Length>100)return BadRequest("La búsqueda admite hasta 100 caracteres.");
 var consulta=db.Clientes.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Activo);
 foreach(var palabra in termino.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(10)){
 var token=palabra;
 consulta=consulta.Where(x=>EF.Functions.Collate(x.Codigo,"SQL_Latin1_General_CP1_CI_AI").Contains(token)||EF.Functions.Collate(x.Nombre,"SQL_Latin1_General_CP1_CI_AI").Contains(token)||EF.Functions.Collate(x.PrimerNombre??"","SQL_Latin1_General_CP1_CI_AI").Contains(token)||EF.Functions.Collate(x.SegundoNombre??"","SQL_Latin1_General_CP1_CI_AI").Contains(token)||EF.Functions.Collate(x.PrimerApellido??"","SQL_Latin1_General_CP1_CI_AI").Contains(token)||EF.Functions.Collate(x.SegundoApellido??"","SQL_Latin1_General_CP1_CI_AI").Contains(token)||(x.NumeroIdentificacion??"").Contains(token)||(x.Identificacion??"").Contains(token));
 }
 return Ok(await consulta.OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Telefono,x.Identificacion,x.NumeroIdentificacion}).Take(20).ToListAsync(ct));
 }
 [HttpGet("buscar-campos")]
 public async Task<IActionResult> BuscarCampos(Guid empresaId,[FromQuery] BusquedaClienteCampos filtros,CancellationToken ct){
 var campos=new[]{("Codigo",filtros.Codigo),("PrimerNombre",filtros.PrimerNombre),("SegundoNombre",filtros.SegundoNombre),("PrimerApellido",filtros.PrimerApellido),("SegundoApellido",filtros.SegundoApellido),("Nombre",filtros.Nombre),("Identificacion",filtros.Identificacion),("NumeroIdentificacion",filtros.NumeroIdentificacion)};
 if(!campos.Any(x=>!string.IsNullOrWhiteSpace(x.Item2)))return BadRequest("Completa al menos un campo para consultar.");
 var consulta=db.Clientes.AsNoTracking().Where(x=>x.EmpresaId==empresaId&&x.Activo);
 foreach(var (campo,valor) in campos){if(string.IsNullOrWhiteSpace(valor))continue;var token=valor.Trim();if(token.Length>100)return BadRequest("Cada campo admite hasta 100 caracteres.");consulta=consulta.Where(x=>EF.Functions.Collate(EF.Property<string>(x,campo)??"","SQL_Latin1_General_CP1_CI_AI").Contains(token));}
 return Ok(await consulta.OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Telefono,x.Identificacion,x.NumeroIdentificacion}).Take(20).ToListAsync(ct));
 }
 [HttpPost]
 public Task<IActionResult> Crear(Guid empresaId,ClienteRequest input,CancellationToken ct)=>Guardar(empresaId,null,input,ct);
 [HttpPost("pos")]
 public Task<IActionResult> CrearPos(Guid empresaId,ClienteRequest input,CancellationToken ct)=>Guardar(empresaId,null,input with { Activo=true, CondicionPago="Contado", DiasCredito=0, LimiteCredito=0, TipoCliente="SinClasificar" },ct);
 [HttpPut("{id:guid}")]
 public Task<IActionResult> Editar(Guid empresaId,Guid id,ClienteRequest input,CancellationToken ct)=>Guardar(empresaId,id,input,ct);
 private async Task<IActionResult> Guardar(Guid empresaId,Guid? id,ClienteRequest p,CancellationToken ct)
 {
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
 var recurso="clientes-"+empresaId;
 await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Clientes ocupados', 1;",ct);
 if(!await db.Empresas.AnyAsync(x=>x.Id==empresaId&&x.Activa,ct))return Problem(statusCode:409,detail:"La empresa no está activa.");
 if(p.MonedaPreferida is not ("GTQ" or "USD"))return Problem(statusCode:400,detail:"Selecciona GTQ o USD.");
 if(p.CondicionPago is not ("Contado" or "Credito") || p.DiasCredito<0 || p.DiasCredito>365 || p.LimiteCredito<0 || p.LimiteCredito>9999999999999999.99m || decimal.Round(p.LimiteCredito,2)!=p.LimiteCredito || (p.CondicionPago=="Contado" && (p.DiasCredito!=0 || p.LimiteCredito!=0)))return Problem(statusCode:400,detail:"Revisa la condición de pago, días de crédito (0 a 365) y límite con hasta dos decimales.");
 if(p.TipoCliente is not ("Persona" or "Empresa" or "SinClasificar"))return Problem(statusCode:400,detail:"Selecciona persona o empresa.");
 var primerNombre=Nombre(p.PrimerNombre);var segundoNombre=Nombre(p.SegundoNombre);var primerApellido=Nombre(p.PrimerApellido);var segundoApellido=Nombre(p.SegundoApellido);
 var nombre=p.TipoCliente=="Persona"?string.Join(" ",new[]{primerNombre,segundoNombre,primerApellido,segundoApellido}.Where(x=>x!=null)):Nombre(p.Nombre)??"";
 if(nombre.Length==0||nombre.Length>200||(p.TipoCliente=="Persona"&&primerNombre==null))return Problem(statusCode:400,detail:"Indica el primer nombre o la razón social. El nombre completo admite hasta 200 caracteres.");
 var numeroIdentificacion=Limpiar(p.NumeroIdentificacion)?.ToUpperInvariant().Replace("-", "").Replace(" ", "").Replace("\t", "");
 numeroIdentificacion=Limpiar(numeroIdentificacion);
 var tipoIdentificacion=Limpiar(p.TipoIdentificacion);
 if((numeroIdentificacion==null)!=(tipoIdentificacion==null)|| (tipoIdentificacion!=null&&tipoIdentificacion is not ("DPI" or "Pasaporte")))return Problem(statusCode:400,detail:"Selecciona DPI o pasaporte e indica su número, o deja ambos campos vacíos.");
 if(p.TipoCliente=="Empresa"&&(primerNombre!=null||segundoNombre!=null||primerApellido!=null||segundoApellido!=null))return Problem(statusCode:400,detail:"Para empresas utiliza razón social; los nombres personales deben quedar vacíos.");
 var row=id.HasValue?await db.Clientes.SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresaId,ct):new Cliente{EmpresaId=empresaId};
 if(row==null)return NotFound();
 if(id.HasValue&&p.Version!=row.Version)return Problem(statusCode:409,detail:"El cliente cambió. Actualiza la lista antes de editar.");
 if(!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var usuarioId))return Unauthorized();
 var usuario=await db.Usuarios.Where(x=>x.Id==usuarioId).Select(x=>x.NombreUsuario).SingleAsync(ct);
 if(!id.HasValue){
 var numero=await db.Clientes.CountAsync(x=>x.EmpresaId==empresaId,ct)+1;
 do { row.Codigo=$"CLI-{numero++:D6}"; } while(await db.Clientes.AnyAsync(x=>x.EmpresaId==empresaId&&x.Codigo==row.Codigo,ct));
 }
 row.TipoCliente=p.TipoCliente;row.PrimerNombre=primerNombre;row.SegundoNombre=segundoNombre;row.PrimerApellido=primerApellido;row.SegundoApellido=segundoApellido;
 row.TipoIdentificacion=tipoIdentificacion;row.NumeroIdentificacion=numeroIdentificacion;
 row.Nombre=nombre;row.Identificacion=Limpiar(p.Identificacion)?.ToUpperInvariant().Replace("-", "").Replace(" ", "").Replace("\t", "");
 row.MonedaPreferida=p.MonedaPreferida;row.Correo=Limpiar(p.Correo);row.Telefono=Limpiar(p.Telefono);row.Direccion=Limpiar(p.Direccion);row.Activo=p.Activo;
 row.DireccionEntrega=Limpiar(p.DireccionEntrega); row.CondicionPago=p.CondicionPago;row.DiasCredito=p.DiasCredito;row.LimiteCredito=p.LimiteCredito;
 row.Version=Guid.NewGuid();
 if(id.HasValue){row.UpdatedAtUtc=DateTimeOffset.UtcNow;row.ActualizadoPor=usuario;}
 else{row.CreadoPor=usuario;db.Clientes.Add(row);}
 try{await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return id.HasValue?Ok(row):StatusCode(201,row);}
 catch(DbUpdateConcurrencyException){return Problem(statusCode:409,detail:"El cliente cambió. Actualiza la lista antes de editar.");}
 catch(DbUpdateException e) when(e.InnerException is SqlException {Number:2601 or 2627}){return Problem(statusCode:409,detail:"Ya existe un cliente con ese código o identificación en esta empresa.");}
 }
 private static string? Nombre(string? s)=>string.IsNullOrWhiteSpace(s)?null:System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
 private static string? Limpiar(string? s)=>string.IsNullOrWhiteSpace(s)?null:s.Trim();
}
