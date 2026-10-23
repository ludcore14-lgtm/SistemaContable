using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;

var database = "SistemaContable_EntregasVentaTests_" + Guid.NewGuid().ToString("N");
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB", InitialCatalog = database, IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
var key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
var password = Environment.GetEnvironmentVariable("SISTEMA_TEST_PASSWORD") ?? Guid.NewGuid().ToString("N") + "A!";
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders(); builder.WebHost.UseUrls(args.Contains("--preview") ? "http://127.0.0.1:5088" : "http://127.0.0.1:0");
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://127.0.0.1:5181").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddApplicationServices();

builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<JwtSettings>>(Microsoft.Extensions.Options.Options.Create(new JwtSettings { Key = key, Issuer = "tests", Audience = "tests", ExpirationMinutes = 10 }));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidIssuer = "tests", ValidateAudience = true, ValidAudience = "tests", ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), ValidateLifetime = true });
builder.Services.AddAuthorization(o => o.AddPolicy("SuperUsuario", p => p.RequireAuthenticatedUser().RequireClaim("esSuperUsuario", "true")));
builder.Services.AddScoped<AccesoAplicacionFilter>();
builder.Services.AddControllers(o => o.Filters.AddService<AccesoAplicacionFilter>()).AddApplicationPart(typeof(AuthController).Assembly);
await using var app = builder.Build(); app.UseMiddleware<SistemaContable.Api.Middleware.ExceptionHandlingMiddleware>(); app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
int passed = 0;
void Pass(bool result, string name) { if (!result) throw new Exception(name); Console.WriteLine($"PASS {++passed}: {name}"); }
try
{
    await db.Database.MigrateAsync();
    var empresa = new Empresa { Nombre = "Bodegas de prueba", RegimenIva="General" }; var otra = new Empresa { Nombre = "Empresa ajena" };
    var usuario = new Usuario { Nombre = "Administrador de prueba", NombreUsuario = "admin", PasswordHash = new PasswordService().HashPassword(password), EsSuperUsuario = true };
    var normal = new Usuario { Nombre = "Operador", NombreUsuario = "oper", PasswordHash = new PasswordService().HashPassword(password) };
    var unidad = new UnidadMedida { EmpresaId = empresa.Id, Codigo = "UND", Nombre = "Unidad" };
    var central = new Bodega { EmpresaId = empresa.Id, Codigo = "C", Nombre = "Central" };
    var tienda = new Bodega { EmpresaId = empresa.Id, Codigo = "T", Nombre = "Tienda" };
    var vacia = new Bodega { EmpresaId = empresa.Id, Codigo = "V", Nombre = "VacÃ­a" };
    var ajena = new Bodega { EmpresaId = otra.Id, Codigo = "A", Nombre = "Ajena" };
    var articulo = new Articulo { EmpresaId = empresa.Id, Codigo = "P1", Nombre = "Producto de prueba", UnidadMedidaId = unidad.Id, BodegaPredeterminadaId = central.Id, TipoProducto = "Venta" };
    var articulo2 = new Articulo { EmpresaId = empresa.Id, Codigo = "P2", Nombre = "Otro producto", UnidadMedidaId = unidad.Id, BodegaPredeterminadaId = central.Id, TipoProducto = "Venta" };
    var link = new UsuarioEmpresa { UsuarioId = normal.Id, EmpresaId = empresa.Id, Activo = true };
    var rol = new Rol { EmpresaId = empresa.Id, Nombre = "Operador", Activo = true };
    db.AddRange(empresa, otra, usuario, normal, unidad, central, tienda, vacia, ajena, articulo, articulo2, link, rol);
    db.ArticulosBodegas.Add(new ArticuloBodega { EmpresaId = empresa.Id, ArticuloId = articulo.Id, BodegaId = central.Id });
    db.UsuarioEmpresaRoles.Add(new UsuarioEmpresaRol { UsuarioEmpresaId = link.Id, RolId = rol.Id });
    await db.SaveChangesAsync(); await new PermisoCatalogoService(db).SincronizarAsync();
    await app.StartAsync(); using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    var root = $"/api/empresas/{empresa.Id}/inventario-movimientos";
    async Task<JsonObject> Login(string nombre) => (await (await client.PostAsJsonAsync("/api/auth/login", new { nombreUsuario = nombre, password, empresaId = empresa.Id })).Content.ReadFromJsonAsync<JsonObject>())!;
    async Task Status(HttpResponseMessage response, HttpStatusCode code, string name) => Pass(response.StatusCode == code, name + $" (HTTP {(int)response.StatusCode})");


    var cliente=new Cliente{EmpresaId=empresa.Id,Nombre="Cliente contado",Codigo="CLI-1",Identificacion="CF"};db.Clientes.Add(cliente);
    db.ExistenciasInventario.Add(new(){EmpresaId=empresa.Id,ArticuloId=articulo.Id,BodegaId=central.Id,Cantidad=10});
    db.ExistenciasInventario.Add(new(){EmpresaId=empresa.Id,ArticuloId=articulo2.Id,BodegaId=central.Id,Cantidad=2});
    await db.SaveChangesAsync();
    var hoy=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));var ordenUrl=$"/api/empresas/{empresa.Id}/documentos-venta/Orden";var url=$"/api/empresas/{empresa.Id}/entregas-venta";
    var admin=(await Login("admin"))["token"]!.GetValue<string>();var oper=(await Login("oper"))["token"]!.GetValue<string>();
    await Status(await client.GetAsync(url),HttpStatusCode.Unauthorized,"Anónimo no consulta entregas");
    client.DefaultRequestHeaders.Authorization=new("Bearer",oper);await Status(await client.GetAsync(url+"/opciones"),HttpStatusCode.Forbidden,"Sin permiso no consulta");
    client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
    async Task<JsonObject> Orden(decimal cantidad=4,bool segunda=false,Guid? productoId=null){var ls=new List<object>{new{articuloId=productoId??articulo.Id,cantidad,precio=75,iva=12}};if(segunda)ls.Add(new{articuloId=articulo2.Id,cantidad=2m,precio=10,iva=12});var resp=await client.PostAsJsonAsync(ordenUrl,new{bodegaId=central.Id,clienteId=cliente.Id,fecha=hoy,moneda="GTQ",lineas=ls});if(resp.StatusCode!=HttpStatusCode.Created)throw new Exception(await resp.Content.ReadAsStringAsync());return(await resp.Content.ReadFromJsonAsync<JsonObject>())!;}
    object Payload(JsonObject o,decimal cantidad=2,Guid? bodega=null,Guid? solicitud=null,Guid? version=null,bool segunda=false){var ls=new List<object>{new{lineaOrden=0,cantidad}};if(segunda)ls.Add(new{lineaOrden=1,cantidad=2m});return new{ordenId=o["id"]!.GetValue<Guid>(),bodegaId=bodega??central.Id,versionOrden=version??o["version"]!.GetValue<Guid>(),solicitudId=solicitud??Guid.NewGuid(),observaciones="Entrega de prueba",lineas=ls};}
    var q=await Orden(cantidad:2);var id=q["id"]!.GetValue<Guid>();
    await Status(await client.GetAsync(url+"/opciones"),HttpStatusCode.OK,"Opciones de órdenes y bodegas");
    await Status(await client.GetAsync(url+"/orden/"+id+"?bodegaId="+ajena.Id),HttpStatusCode.BadRequest,"No consulta bodega ajena");
    var consulta=await client.GetAsync(url+"/orden/"+id+"?bodegaId="+central.Id);await Status(consulta,HttpStatusCode.OK,"Consulta existencia y pendiente");var vista=(await consulta.Content.ReadFromJsonAsync<JsonObject>())!;
    Pass(vista["lineas"]![0]!["pendiente"]!.GetValue<decimal>()==2&&vista["lineas"]![0]!["existencia"]!.GetValue<decimal>()==10,"Cantidades correctas antes de entregar");
    await Status(await client.PostAsJsonAsync(url,Payload(q,version:Guid.NewGuid())),HttpStatusCode.Conflict,"Versión obsoleta bloqueada");
    await Status(await client.PostAsJsonAsync(url,Payload(q,cantidad:5)),HttpStatusCode.Conflict,"No excede pendiente");
    await Status(await client.PostAsJsonAsync(url,Payload(q,cantidad:1)),HttpStatusCode.Conflict,"No acepta reducir cantidad de la orden");
    await Status(await client.PostAsJsonAsync(url,Payload(q,cantidad:0)),HttpStatusCode.BadRequest,"No acepta cantidad cero");
    await Status(await client.PostAsJsonAsync(url,Payload(q,cantidad:1.5m)),HttpStatusCode.Conflict,"No acepta cantidad distinta de la orden");
    await Status(await client.PostAsJsonAsync(url,Payload(q,bodega:ajena.Id)),HttpStatusCode.BadRequest,"Bodega ajena no registra");
    await Status(await client.PostAsJsonAsync(url,Payload(q,bodega:vacia.Id)),HttpStatusCode.Conflict,"Existencia insuficiente bloqueada");
    Pass(!await db.EntregasVenta.AnyAsync()&&!await db.MovimientosInventario.AnyAsync(),"Intentos inválidos no dejan documentos ni salidas");
    var sid=Guid.NewGuid();var payload=Payload(q,solicitud:sid);var registro=await client.PostAsJsonAsync(url,payload);await Status(registro,HttpStatusCode.Created,"Registrar entrega completa según orden");var entrega=(await registro.Content.ReadFromJsonAsync<JsonObject>())!;
    Pass(entrega["datos"]!["registradoPor"]!.GetValue<string>().Contains("Administrador de prueba"),"Entrega conserva nombre de usuario para impresión");
    Pass(entrega["ordenNumero"]!.GetValue<string>()==q["numero"]!.GetValue<string>()&&entrega["lineas"]![0]!["cantidad"]!.GetValue<decimal>()==2,"Entrega conserva vínculo y cantidades");
    Pass(await db.ExistenciasInventario.AsNoTracking().Where(x=>x.ArticuloId==articulo.Id&&x.BodegaId==central.Id).Select(x=>x.Cantidad).SingleAsync()==8,"Descuenta solo bodega seleccionada");
    await Status(await client.PostAsJsonAsync(url,payload),HttpStatusCode.OK,"Reintento devuelve entrega existente");Pass(await db.MovimientosInventario.CountAsync()==1&&await db.EntregasVenta.CountAsync()==1,"Reintento no duplica salida");
    await Status(await client.PostAsJsonAsync(url,Payload(q,cantidad:1,solicitud:sid)),HttpStatusCode.Conflict,"Solicitud reutilizada con otros datos rechazada");
    await Status(await client.PostAsJsonAsync(url,Payload(q)),HttpStatusCode.Conflict,"Vista anterior no entrega nuevamente");
    vista=(await(await client.GetAsync(url+"/orden/"+id+"?bodegaId="+central.Id)).Content.ReadFromJsonAsync<JsonObject>())!;
    Pass(vista["lineas"]![0]!["pendiente"]!.GetValue<decimal>()==0&&vista["lineas"]![0]!["entregada"]!.GetValue<decimal>()==2,"Entrega completa consume pendiente");
    q["version"]=vista["version"]!.DeepClone();await Status(await client.PostAsJsonAsync(ordenUrl+"/"+id+"/anular",new{version=q["version"]!.GetValue<Guid>(),motivo="Prueba"}),HttpStatusCode.Conflict,"Orden entregada no se anula");
    var opciones=(await(await client.GetAsync(url+"/opciones")).Content.ReadFromJsonAsync<JsonObject>())!;Pass(!opciones["ordenes"]!.AsArray().Any(x=>x!["id"]!.GetValue<Guid>()==id),"Orden completa desaparece de pendientes");
    var compuesta=await Orden(cantidad:1,segunda:true);await db.ExistenciasInventario.Where(x=>x.ArticuloId==articulo2.Id&&x.BodegaId==central.Id).ExecuteUpdateAsync(x=>x.SetProperty(e=>e.Cantidad,1));var antes=await db.MovimientosInventario.CountAsync();var saldoAntes=await db.ExistenciasInventario.AsNoTracking().Where(x=>x.ArticuloId==articulo.Id&&x.BodegaId==central.Id).Select(x=>x.Cantidad).SingleAsync();
    await Status(await client.PostAsJsonAsync(url,Payload(compuesta,cantidad:1,segunda:true)),HttpStatusCode.Conflict,"Falla de segunda línea bloquea documento completo");
    Pass(await db.MovimientosInventario.CountAsync()==antes&&await db.ExistenciasInventario.AsNoTracking().Where(x=>x.ArticuloId==articulo.Id&&x.BodegaId==central.Id).Select(x=>x.Cantidad).SingleAsync()==saldoAntes,"Revierte primera salida si segunda falla");
    await db.ExistenciasInventario.Where(x=>x.ArticuloId==articulo2.Id&&x.BodegaId==central.Id).ExecuteUpdateAsync(x=>x.SetProperty(e=>e.Cantidad,2));
    await Status(await client.PostAsJsonAsync(ordenUrl+"/"+compuesta["id"]!.GetValue<Guid>()+"/anular",new{version=compuesta["version"]!.GetValue<Guid>(),motivo="Liberar reserva de prueba fallida"}),HttpStatusCode.OK,"Anular orden pendiente libera reserva tras entrega fallida");
    var concurrente=await Orden(cantidad:2);var resultados=await Task.WhenAll(client.PostAsJsonAsync(url,Payload(concurrente)),client.PostAsJsonAsync(url,Payload(concurrente)));Pass(resultados.Count(x=>x.StatusCode==HttpStatusCode.Created)==1&&resultados.Count(x=>x.StatusCode==HttpStatusCode.Conflict)==1,"Entregas simultáneas no sobreentregan");
    var otraOrden=await Orden(cantidad:1);await db.Articulos.Where(x=>x.Id==articulo.Id).ExecuteUpdateAsync(x=>x.SetProperty(a=>a.Activo,false));await Status(await client.PostAsJsonAsync(url,Payload(otraOrden,cantidad:1)),HttpStatusCode.Conflict,"Artículo inactivo bloqueado");await db.Articulos.Where(x=>x.Id==articulo.Id).ExecuteUpdateAsync(x=>x.SetProperty(a=>a.Activo,true));
    foreach(var codigo in new[]{CatalogoPermisos.OrdenesVer})db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=(await db.Permisos.SingleAsync(x=>x.Codigo==codigo)).Id});await db.SaveChangesAsync();client.DefaultRequestHeaders.Authorization=new("Bearer",oper);
    await Status(await client.GetAsync(url),HttpStatusCode.OK,"Lectura de órdenes permite consultar entregas");await Status(await client.PostAsJsonAsync(url,Payload(otraOrden,cantidad:1)),HttpStatusCode.Forbidden,"Lectura no concede salida");
    db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=(await db.Permisos.SingleAsync(x=>x.Codigo==CatalogoPermisos.InventarioMovimientosCrear)).Id});await db.SaveChangesAsync();
    await Status(await client.PostAsJsonAsync(url,Payload(otraOrden,cantidad:1)),HttpStatusCode.Created,"Lectura y permiso de salida permiten entregar");
    await Status(await client.GetAsync(url.Replace(empresa.Id.ToString(),otra.Id.ToString())),HttpStatusCode.Forbidden,"Empresa ajena no consulta entregas");
    client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
    var productoReserva=new Articulo{EmpresaId=empresa.Id,Codigo="RESERVA-TOTAL",Nombre="Reserva total",UnidadMedidaId=unidad.Id,BodegaPredeterminadaId=central.Id,TipoProducto="Venta"};db.Articulos.Add(productoReserva);db.ExistenciasInventario.Add(new(){EmpresaId=empresa.Id,ArticuloId=productoReserva.Id,BodegaId=central.Id,Cantidad=3});await db.SaveChangesAsync();
    var ordenReservaTotal=await Orden(cantidad:3,productoId:productoReserva.Id);
    await Status(await client.PostAsJsonAsync(url,Payload(ordenReservaTotal,cantidad:3)),HttpStatusCode.Created,"Entrega puede consumir toda la existencia reservada por su propia orden");
    Pass(await db.ExistenciasInventario.AsNoTracking().Where(x=>x.ArticuloId==productoReserva.Id).SumAsync(x=>x.Cantidad)==0,"Entrega de reserva total descuenta cantidad exacta sin bloquearse a sí misma");
    // Integración: el costo se contabiliza en la misma transacción de la entrega.
    var stock=await db.ExistenciasInventario.AsNoTracking().Where(x=>x.ArticuloId==articulo.Id).SumAsync(x=>x.Cantidad);
    db.ValoracionesInventario.Add(new(){EmpresaId=empresa.Id,ArticuloId=articulo.Id,SolicitudId=Guid.NewGuid(),Moneda="GTQ",CantidadApertura=stock,CantidadValorada=stock,CostoApertura=20,CostoDocumento=20,TipoCambio=1,ValorTotal=stock*20,UsuarioId=usuario.Id,UsuarioNombre="admin"});
    var inv=new CuentaContable{EmpresaId=empresa.Id,Codigo="1",Nombre="Inventario",Tipo=TipoCuenta.Activo};var costo=new CuentaContable{EmpresaId=empresa.Id,Codigo="5",Nombre="Costo",Tipo=TipoCuenta.Costo};db.CuentasContables.AddRange(inv,costo);
    var periodo=new PeriodoContable{EmpresaId=empresa.Id,Anio=hoy.Year,Mes=hoy.Month,FechaInicio=hoy.AddDays(-1),FechaFin=hoy.AddDays(1)};db.PeriodosContables.Add(periodo);
    db.IntegracionesInventario.Add(new(){EmpresaId=empresa.Id,SolicitudId=Guid.NewGuid(),FechaInicio=hoy,InventarioId=inv.Id,SalidaId=costo.Id,EntradaGtqId=costo.Id,EntradaUsdId=costo.Id,PositivoId=costo.Id,NegativoId=costo.Id,AperturaId=costo.Id,ValorBase=stock*20});await db.SaveChangesAsync();
    var valorada=await Orden(cantidad:1);await Status(await client.PostAsJsonAsync(url,Payload(valorada,cantidad:1)),HttpStatusCode.Created,"Entrega integrada registra costo");
    var asiento=await db.AsientosContables.AsNoTracking().SingleAsync();var detalles=await db.DetallesAsiento.AsNoTracking().Where(x=>x.AsientoContableId==asiento.Id).ToListAsync();Pass(detalles.Sum(x=>x.Debe)==20&&detalles.Sum(x=>x.Haber)==20&&detalles.Single(x=>x.CuentaContableId==costo.Id).Debe==20,"Costo de venta e inventario cuadran");
    Pass(await db.ValoracionesInventario.AsNoTracking().Select(x=>x.CantidadValorada).SingleAsync()==stock-1,"Valoración coincide con existencia restante");
    var cerrado=await Orden(cantidad:1);await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,true));var numeroEntregas=await db.EntregasVenta.CountAsync();
    await Status(await client.PostAsJsonAsync(url,Payload(cerrado,cantidad:1)),HttpStatusCode.Conflict,"Período cerrado bloquea entrega integrada");Pass(await db.EntregasVenta.CountAsync()==numeroEntregas&&await db.AsientosContables.CountAsync()==1,"Fallo contable no deja entrega ni asiento parcial");
    Console.WriteLine($"COMPLETADO: {passed} comprobaciones de entregas de venta.");
}
finally {await app.StopAsync();await db.Database.EnsureDeletedAsync();}
