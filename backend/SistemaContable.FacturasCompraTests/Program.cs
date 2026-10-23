using SistemaContable.Api.Services.Compras;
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

var database = "SistemaContable_FacturasTests_" + Guid.NewGuid().ToString("N");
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
    var empresa = new Empresa { Nombre = "Bodegas de prueba" }; var otra = new Empresa { Nombre = "Empresa ajena" };
    var usuario = new Usuario { Nombre = "Administrador de prueba", NombreUsuario = "admin", PasswordHash = new PasswordService().HashPassword(password), EsSuperUsuario = true };
    var normal = new Usuario { Nombre = "Operador", NombreUsuario = "oper", PasswordHash = new PasswordService().HashPassword(password) };
    var unidad = new UnidadMedida { EmpresaId = empresa.Id, Codigo = "UND", Nombre = "Unidad" };
    var central = new Bodega { EmpresaId = empresa.Id, Codigo = "C", Nombre = "Central" };
    var tienda = new Bodega { EmpresaId = empresa.Id, Codigo = "T", Nombre = "Tienda" };
    var vacia = new Bodega { EmpresaId = empresa.Id, Codigo = "V", Nombre = "Vacía" };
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
    Task<decimal> Saldo(Guid bodega) => db.ExistenciasInventario.Where(x => x.EmpresaId == empresa.Id && x.ArticuloId == articulo.Id && x.BodegaId == bodega).Select(x => x.Cantidad).SingleOrDefaultAsync();



 var url=$"/api/empresas/{empresa.Id}/facturas-compra";
 await Status(await client.GetAsync(url),HttpStatusCode.Unauthorized,"Consulta anónima rechazada");
 var admin=(await Login("admin"))["token"]!.GetValue<string>();var oper=(await Login("oper"))["token"]!.GetValue<string>();
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);
 await Status(await client.GetAsync(url+"/opciones"),HttpStatusCode.Forbidden,"Opciones sin permiso rechazadas");
 await Status(await client.PostAsJsonAsync(url,new FacturaCompraRequest()),HttpStatusCode.Forbidden,"Creación sin permiso rechazada");
 var codigos=new[]{"1.1.4.1","2.3.1","2.3.2","5.1","4.2","6.1","3.1","2.1","2.2","1.1.5.1"};
 var cuentas=codigos.Select(c=>new CuentaContable{EmpresaId=empresa.Id,Codigo=c,Nombre=c,Tipo=c.StartsWith("1")?TipoCuenta.Activo:c.StartsWith("2")?TipoCuenta.Pasivo:c.StartsWith("3")?TipoCuenta.Patrimonio:c.StartsWith("4")?TipoCuenta.Ingreso:c.StartsWith("5")?TipoCuenta.Costo:TipoCuenta.Gasto}).ToList();
 var hoy=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));var periodo=new PeriodoContable{EmpresaId=empresa.Id,Anio=hoy.Year,Mes=hoy.Month,FechaInicio=new(hoy.Year,hoy.Month,1),FechaFin=new(hoy.Year,hoy.Month,DateTime.DaysInMonth(hoy.Year,hoy.Month))};
 var proveedor=new Proveedor{EmpresaId=empresa.Id,Codigo="PRV-000001",Nombre="Proveedor prueba",Identificacion="TEST",CreadoPor="admin"};db.AddRange(cuentas);db.AddRange(periodo,proveedor);await db.SaveChangesAsync();
 foreach(var codigo in new[]{CatalogoPermisos.FacturasCompraVer,CatalogoPermisos.FacturasCompraCrear})db.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=(await db.Permisos.SingleAsync(x=>x.Codigo==codigo)).Id});await db.SaveChangesAsync();
 await Status(await client.GetAsync(url+"/opciones"),HttpStatusCode.OK,"Rol asignado consulta opciones");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
 var valoracion=$"/api/empresas/{empresa.Id}/inventario-valoracion";
 await Status(await client.PostAsJsonAsync(valoracion+"/apertura",new{solicitudId=Guid.NewGuid(),articuloId=articulo.Id,cantidadEsperada=0,costo=new{costoUnitario=0,moneda="GTQ",tipoCambio=1},motivo="Prueba"}),HttpStatusCode.OK,"Abrir valoración de prueba");
 await Status(await client.PostAsJsonAsync($"/api/empresas/{empresa.Id}/inventario-contabilidad/activar",new{solicitudId=Guid.NewGuid(),valorEsperado=0}),HttpStatusCode.OK,"Activar integración de prueba");
 async Task<Guid> Entrada(decimal costo,string moneda="GTQ",decimal tasa=1){var res=await client.PostAsJsonAsync(root,new{solicitudId=Guid.NewGuid(),articuloId=articulo.Id,tipo="Entrada",cantidad=2,bodegaDestinoId=central.Id,motivo="Compra prueba",costo=new{costoUnitario=costo,moneda,tipoCambio=tasa}});res.EnsureSuccessStatusCode();return(await res.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();}
 FacturaCompraRequest Datos(Guid movimiento,string referencia="F-1",string tratamiento="General",string moneda="USD",decimal tasa=7.5m)=>new(){SolicitudId=Guid.NewGuid(),ProveedorId=proveedor.Id,Referencia=referencia,Fecha=hoy,Vencimiento=hoy.AddDays(30),Moneda=moneda,TipoCambio=tasa,Tratamiento=tratamiento,MotivoFiscal=tratamiento=="General"?"":"Documento fiscal revisado",CreditoFiscalConfirmado=tratamiento=="General",CuentaProveedorId=cuentas.Single(x=>x.Codigo==(moneda=="USD"?"2.2":"2.1")).Id,CuentaIvaId=tratamiento=="General"?cuentas.Single(x=>x.Codigo=="1.1.5.1").Id:null,Movimientos=[movimiento]};
 async Task Revisar(FacturaCompraRequest f){var res=await client.PostAsJsonAsync(url+"/vista-previa",f);if(!res.IsSuccessStatusCode)throw new Exception(await res.Content.ReadAsStringAsync());var o=(await res.Content.ReadFromJsonAsync<JsonObject>())!;f.HuellaEsperada=o["huella"]!.GetValue<string>();}
 var entrada=await Entrada(100,"USD",7.5m);
 var f=Datos(entrada);
 var malo=Datos(entrada);malo.CreditoFiscalConfirmado=false;await Status(await client.PostAsJsonAsync(url+"/vista-previa",malo),HttpStatusCode.BadRequest,"Crédito fiscal requiere revisión explícita");
 malo=Datos(entrada);malo.TipoCambio=7.6m;await Status(await client.PostAsJsonAsync(url+"/vista-previa",malo),HttpStatusCode.Conflict,"Diferencia de tasa no se oculta");
 malo=Datos(entrada);malo.ProveedorId=Guid.NewGuid();await Status(await client.PostAsJsonAsync(url+"/vista-previa",malo),HttpStatusCode.BadRequest,"Proveedor ajeno/inexistente rechazado");
 malo=Datos(entrada);malo.CuentaIvaId=cuentas.Single(x=>x.Codigo=="1.1.4.1").Id;await Status(await client.PostAsJsonAsync(url+"/vista-previa",malo),HttpStatusCode.BadRequest,"IVA no utiliza inventario");
 malo=Datos(entrada);malo.CuentaProveedorId=cuentas.Single(x=>x.Codigo=="2.3.1").Id;await Status(await client.PostAsJsonAsync(url+"/vista-previa",malo),HttpStatusCode.BadRequest,"Deuda no utiliza recepción pendiente");
 await Revisar(f);Pass(await db.FacturasCompra.CountAsync()==0,"Vista previa no registra documentos");
 var qty=await Saldo(central.Id);var val=await db.ValoracionesInventario.Select(x=>x.ValorTotal).SingleAsync();
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);
 // La revisión está ligada al usuario que confirma.
 await Status(await client.PostAsJsonAsync(url,f),HttpStatusCode.Conflict,"Otro usuario requiere su propia revisión");
 await Revisar(f);await Status(await client.PostAsJsonAsync(url,f),HttpStatusCode.OK,"Rol autorizado registra factura USD");
 var factura=await db.FacturasCompra.AsNoTracking().SingleAsync();
 Pass(factura.Neto==200&&factura.Iva==24&&factura.Total==224&&factura.TotalGtq==1680,"Neto e IVA separados en USD y GTQ");
 var detalles=await db.DetallesAsiento.Where(x=>x.AsientoContableId==factura.AsientoId).ToListAsync();
 Pass(detalles.Sum(x=>x.Debe)==1680&&detalles.Sum(x=>x.Haber)==1680&&detalles.Sum(x=>x.HaberOriginal)==224,"Asiento cuadrado con moneda original");
 Pass(await Saldo(central.Id)==qty&&await db.ValoracionesInventario.Select(x=>x.ValorTotal).SingleAsync()==val,"Factura no cambia existencias ni valoración");
 await Status(await client.PostAsJsonAsync(url,f),HttpStatusCode.OK,"Reintento idempotente");Pass(await db.FacturasCompra.CountAsync()==1,"No duplica deuda");
 malo=Datos(entrada,"F-2");await Status(await client.PostAsJsonAsync(url+"/vista-previa",malo),HttpStatusCode.Conflict,"Recepción no se factura dos veces");
 await Status(await client.GetAsync(url.Replace(empresa.Id.ToString(),otra.Id.ToString())),HttpStatusCode.Forbidden,"Aislamiento de empresa");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
 await Status(await client.PatchAsJsonAsync($"/api/empresas/{empresa.Id}/asientos-contables/{factura.AsientoId}/anular",new{motivoAnulacion="Prueba",anuladoPor="admin"}),HttpStatusCode.Conflict,"Asiento vinculado protegido");
 await Status(await client.PostAsJsonAsync(valoracion+"/correcciones/vista-previa",new{solicitudId=Guid.NewGuid(),movimientoId=entrada,costo=new{costoUnitario=101,moneda="USD",tipoCambio=7.5m},motivo="Prueba"}),HttpStatusCode.Conflict,"Recepción facturada no admite corrección aislada");
 var e2=await Entrada(50);var pequeno=Datos(e2,"PC-1","Pequeno","GTQ",1);await Revisar(pequeno);
 await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.Cerrado,true));
 await Status(await client.PostAsJsonAsync(url,pequeno),HttpStatusCode.Conflict,"Período cerrado bloquea factura");Pass(await db.FacturasCompra.CountAsync()==1,"Fallo no guarda deuda parcial");
 await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(p=>p.Cerrado,false));
 var dos=await Task.WhenAll(client.PostAsJsonAsync(url,pequeno),client.PostAsJsonAsync(url,pequeno));Pass(dos.All(x=>x.StatusCode==HttpStatusCode.OK)&&await db.FacturasCompra.CountAsync()==2,"Confirmaciones concurrentes idempotentes");
 var pc=await db.FacturasCompra.SingleAsync(x=>x.Referencia=="PC-1");Pass(pc.Iva==0&&pc.Total==100,"Pequeño no agrega 5 % ni genera crédito fiscal");
 var e3=await Entrada(25);var exenta=Datos(e3,"EX-1","Exenta","GTQ",1);await Revisar(exenta);await Status(await client.PostAsJsonAsync(url,exenta),HttpStatusCode.OK,"Factura exenta registrada");
 Pass((await db.FacturasCompra.SingleAsync(x=>x.Referencia=="EX-1")).Iva==0,"Exenta conserva IVA cero");
 var e4=await Entrada(10);var dupli=Datos(e4,"EX-1","Exenta","GTQ",1);await Status(await client.PostAsJsonAsync(url+"/vista-previa",dupli),HttpStatusCode.Conflict,"Referencia duplicada por proveedor rechazada");
 var pendiente=await client.GetFromJsonAsync<JsonObject>(url+"/pendientes");Pass(pendiente!["total"]!.GetValue<int>()==1,"Solo quedan recepciones no facturadas");
 var cuentaPendienteUsd=cuentas.Single(x=>x.Codigo=="2.3.2").Id;var saldoPendiente=await (from d in db.DetallesAsiento join a in db.AsientosContables on d.AsientoContableId equals a.Id where d.CuentaContableId==cuentaPendienteUsd&&!a.Anulado select d.Haber-d.Debe).SumAsync();Pass(saldoPendiente==0,"Factura cancela recepción pendiente USD");

 var detalleFactura=await client.GetFromJsonAsync<JsonObject>(url+"/"+factura.Id);
 Pass(detalleFactura!["asientoNumero"]!.GetValue<int>()==await db.AsientosContables.Where(x=>x.Id==factura.AsientoId).Select(x=>x.Numero).SingleAsync(),"Detalle entrega número legible del asiento");
 var fechada=Datos(e4,"FECHAS","Exenta","GTQ",1);fechada.Fecha=hoy.AddDays(-10);fechada.FechaContable=hoy;
 await Revisar(fechada);await Status(await client.PostAsJsonAsync(url,fechada),HttpStatusCode.OK,"Documento anterior a recepción con fecha contable actual");
 var ff=await db.FacturasCompra.SingleAsync(x=>x.Referencia=="FECHAS");
 Pass(ff.Fecha==hoy.AddDays(-10)&&ff.FechaContable==hoy&&await db.AsientosContables.Where(x=>x.Id==ff.AsientoId).Select(x=>x.Fecha).SingleAsync()==hoy,"Fechas separadas y asiento en período contable");
 FacturaCompraRequest Directa(string referencia="DIRECTA",string moneda="GTQ",decimal tasa=1){var d=Datos(Guid.Empty,referencia,"General",moneda,tasa);d.Movimientos=[];d.ConEntradaMercancia=true;d.Fecha=hoy.AddDays(-5);d.FechaContable=hoy;d.Entradas=[new(){ArticuloId=articulo.Id,BodegaId=central.Id,Cantidad=3,Costo=10},new(){ArticuloId=articulo.Id,BodegaId=tienda.Id,Cantidad=2,Costo=15}];return d;}
 var directa=Directa();var inicialStock=await Saldo(central.Id);var inicialValor=await db.ValoracionesInventario.AsNoTracking().Select(x=>x.ValorTotal).SingleAsync();
 var inicialMov=await db.MovimientosInventario.CountAsync();var inicialAs=await db.AsientosContables.CountAsync();
 await Revisar(directa);
 Pass(await Saldo(central.Id)==inicialStock&&await db.MovimientosInventario.CountAsync()==inicialMov&&await db.AsientosContables.CountAsync()==inicialAs,"Vista previa directa no escribe inventario ni asientos");
 var invalida=Directa("MALA");invalida.Entradas[1].BodegaId=ajena.Id;await Status(await client.PostAsJsonAsync(url+"/vista-previa",invalida),HttpStatusCode.BadRequest,"Bodega ajena rechazada en segunda línea");
 invalida=Directa("DEC");invalida.Entradas[0].Costo=10.00001m;await Status(await client.PostAsJsonAsync(url+"/vista-previa",invalida),HttpStatusCode.BadRequest,"Costo con cinco decimales rechazado");
 invalida=Directa("CANT");invalida.Entradas[0].Cantidad=1.5m;await Status(await client.PostAsJsonAsync(url+"/vista-previa",invalida),HttpStatusCode.BadRequest,"Unidad entera conserva regla en factura directa");
 invalida=Directa("CERO");invalida.Entradas[0].Costo=0;await Status(await client.PostAsJsonAsync(url+"/vista-previa",invalida),HttpStatusCode.BadRequest,"Factura directa no admite costo cero");
 invalida=Directa("ANTERIOR");invalida.FechaContable=hoy.AddDays(-1);await Status(await client.PostAsJsonAsync(url+"/vista-previa",invalida),HttpStatusCode.BadRequest,"Recepción directa se contabiliza en fecha actual");
 invalida=Directa("MIXTA");invalida.Movimientos=[e4];await Status(await client.PostAsJsonAsync(url+"/vista-previa",invalida),HttpStatusCode.BadRequest,"No mezcla recepción y entrada nueva");
 // Una falla al guardar la factura ocurre después de las dos entradas: todo debe revertirse.
 await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER PruebaFalloFactura ON FacturasCompra AFTER INSERT AS BEGIN IF EXISTS(SELECT 1 FROM inserted WHERE Referencia='FALLA-COMPUESTA') THROW 51008, 'Fallo simulado al guardar factura', 1; END");
 var falla=Directa("FALLA-COMPUESTA");await Revisar(falla);var respuestaFallo=await client.PostAsJsonAsync(url,falla);Pass(!respuestaFallo.IsSuccessStatusCode,"Fallo simulado de persistencia rechazado");
 Pass(await Saldo(central.Id)==inicialStock&&await db.MovimientosInventario.CountAsync()==inicialMov&&await db.AsientosContables.CountAsync()==inicialAs&&await db.ValoracionesInventario.AsNoTracking().Select(x=>x.ValorTotal).SingleAsync()==inicialValor&&!await db.FacturasCompra.AnyAsync(x=>x.Referencia=="FALLA-COMPUESTA"),"Rollback revierte entradas, valoración, asientos y factura completos");
 await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PruebaFalloFactura");
 directa.Entradas[0].Costo=11;await Status(await client.PostAsJsonAsync(url,directa),HttpStatusCode.Conflict,"Cambiar costo invalida revisión");directa.Entradas[0].Costo=10;await Revisar(directa);
 var confirmaciones=await Task.WhenAll(client.PostAsJsonAsync(url,directa),client.PostAsJsonAsync(url,directa));
 Pass(confirmaciones.All(x=>x.IsSuccessStatusCode)&&await db.FacturasCompra.CountAsync(x=>x.Referencia=="DIRECTA")==1&&await db.MovimientosInventario.CountAsync()==inicialMov+2,"Doble confirmación directa crea una factura y solo dos entradas");
 var fd=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.Referencia=="DIRECTA");
 Pass(fd.ConEntradaMercancia&&fd.Neto==60&&fd.Iva==7.2m&&fd.Total==67.2m&&await Saldo(central.Id)==inicialStock+3&&await Saldo(tienda.Id)==2&&await db.ValoracionesInventario.AsNoTracking().Select(x=>x.ValorTotal).SingleAsync()==inicialValor+60,"Entrada directa actualiza mercancía, costo, IVA y deuda");
 Pass(await db.LineasFacturaCompra.CountAsync(x=>x.FacturaId==fd.Id)==2,"Cada línea conserva vínculo con su entrada");
 var cuentaPendienteGtq=cuentas.Single(x=>x.Codigo=="2.3.1").Id;
 var saldoDirecta=await (from d in db.DetallesAsiento join a in db.AsientosContables on d.AsientoContableId equals a.Id where d.CuentaContableId==cuentaPendienteGtq&&!a.Anulado select d.Haber-d.Debe).SumAsync();
 Pass(saldoDirecta==0,"Entradas directas quedan totalmente facturadas sin recepción pendiente");
 var usd=Directa("DIRECTA-USD","USD",7.5m);await Revisar(usd);await Status(await client.PostAsJsonAsync(url,usd),HttpStatusCode.OK,"Factura con mercancía en USD");
 var fu=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.Referencia=="DIRECTA-USD");Pass(fu.Total==67.2m&&fu.TotalGtq==504&&fu.TipoCambio==7.5m,"USD conserva importe original y valoración GTQ");
 var valorFinal=await db.ValoracionesInventario.AsNoTracking().Select(x=>x.ValorTotal).SingleAsync();var invId=cuentas.Single(x=>x.Codigo=="1.1.4.1").Id;
 var saldoInventario=await (from d in db.DetallesAsiento join a in db.AsientosContables on d.AsientoContableId equals a.Id where d.CuentaContableId==invId&&!a.Anulado select d.Debe-d.Haber).SumAsync();
 Pass(decimal.Round(valorFinal,2)==saldoInventario,"Inventario y contabilidad concilian después de ambos flujos");


 FacturaCompraRequest Fel(){var f=Directa();f.EsFel=true;f.SerieFel=Guid.NewGuid().ToString("N")[..8];f.NumeroFel="123456789";f.TipoDte="FACT";return f;}
 var fel=Fel();var felInvalida=Fel();felInvalida.AutorizacionFel="12345";await Status(await client.PostAsJsonAsync(url+"/vista-previa",felInvalida),HttpStatusCode.BadRequest,"UUID opcional inválido rechazado");
 felInvalida=Fel();felInvalida.SerieFel="";await Status(await client.PostAsJsonAsync(url+"/vista-previa",felInvalida),HttpStatusCode.BadRequest,"FEL exige serie separada");
 felInvalida=Fel();felInvalida.NumeroFel="1.2";await Status(await client.PostAsJsonAsync(url+"/vista-previa",felInvalida),HttpStatusCode.BadRequest,"Número DTE no admite fracciones");
 felInvalida=Fel();felInvalida.TipoDte="NCRE";await Status(await client.PostAsJsonAsync(url+"/vista-previa",felInvalida),HttpStatusCode.BadRequest,"Nota de crédito no se registra como factura");
 felInvalida=Fel();felInvalida.TipoDte="FPEQ";await Status(await client.PostAsJsonAsync(url+"/vista-previa",felInvalida),HttpStatusCode.BadRequest,"DTE pequeño exige tratamiento correspondiente");
 await db.Proveedores.Where(x=>x.Id==proveedor.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Identificacion,(string?)null));
 await Status(await client.PostAsJsonAsync(url+"/vista-previa",fel),HttpStatusCode.BadRequest,"FEL requiere identificación del proveedor");
 await db.Proveedores.Where(x=>x.Id==proveedor.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Identificacion,"TEST"));
 await Revisar(fel);await Status(await client.PostAsJsonAsync(url,fel),HttpStatusCode.OK,"Factura FEL con mercancía registrada");
 var docFel=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==fel.SolicitudId);
 Pass(docFel.EsFel&&docFel.AutorizacionFel==null&&docFel.SerieFel==fel.SerieFel!.ToUpperInvariant()&&docFel.NumeroFel=="123456789"&&docFel.ProveedorIdentificacion=="TEST","FEL se registra sin UUID y conserva serie, número y NIT");
 await Status(await client.PostAsJsonAsync(url,fel),HttpStatusCode.OK,"Reintento FEL idempotente");
 var duplicada=Fel();
 duplicada=Fel();duplicada.SerieFel=fel.SerieFel;duplicada.NumeroFel="000123456789";await Status(await client.PostAsJsonAsync(url+"/vista-previa",duplicada),HttpStatusCode.Conflict,"Serie y número repetidos rechazados incluso con ceros iniciales");
 var pcFel=Fel();pcFel.TipoDte="FPEQ";pcFel.Tratamiento="Pequeno";pcFel.CreditoFiscalConfirmado=false;pcFel.CuentaIvaId=null;pcFel.MotivoFiscal="Documento pequeño contribuyente";await Revisar(pcFel);await Status(await client.PostAsJsonAsync(url,pcFel),HttpStatusCode.OK,"FEL pequeño mantiene tratamiento sin crédito IVA");
 var reciboFel=Fel();reciboFel.ConEntradaMercancia=false;reciboFel.Entradas=[];reciboFel.Movimientos=[await Entrada(7)];await Revisar(reciboFel);await Status(await client.PostAsJsonAsync(url,reciboFel),HttpStatusCode.OK,"FEL basada en recepción existente");


 var pagosUrl=$"/api/empresas/{empresa.Id}/pagos-proveedor";
 var banco=new CuentaContable{EmpresaId=empresa.Id,Codigo="1.1.2.1",Nombre="Banco GTQ",Tipo=TipoCuenta.Activo};
 var bancoUsd=new CuentaContable{EmpresaId=empresa.Id,Codigo="1.1.2.2",Nombre="Banco USD",Tipo=TipoCuenta.Activo};
 var ganancia=new CuentaContable{EmpresaId=empresa.Id,Codigo="4.3",Nombre="Ganancia cambiaria",Tipo=TipoCuenta.Ingreso};
 var perdida=new CuentaContable{EmpresaId=empresa.Id,Codigo="6.2",Nombre="Pérdida cambiaria",Tipo=TipoCuenta.Gasto};
 db.AddRange(banco,bancoUsd,ganancia,perdida);await db.SaveChangesAsync();
 PagoProveedorRequest Abono(Guid facturaId,decimal importe,decimal tasa=1,string referencia="ABONO")=>new(){SolicitudId=Guid.NewGuid(),FacturaId=facturaId,Fecha=hoy,CuentaSalidaId=banco.Id,Referencia=referencia,Importe=importe,TipoCambio=tasa};
 async Task RevisarPago(PagoProveedorRequest p){var res=await client.PostAsJsonAsync(pagosUrl+"/vista-previa",p);if(!res.IsSuccessStatusCode)throw new Exception(await res.Content.ReadAsStringAsync());p.HuellaEsperada=(await res.Content.ReadFromJsonAsync<JsonObject>())!["huella"]!.GetValue<string>();}
 client.DefaultRequestHeaders.Authorization=null;await Status(await client.GetAsync(pagosUrl),HttpStatusCode.Unauthorized,"Pagos rechaza consulta anónima");
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);await Status(await client.GetAsync(pagosUrl+"/opciones"),HttpStatusCode.Forbidden,"Facturas no concede permiso de pagos");
 await Status(await client.PostAsJsonAsync(pagosUrl,Abono(factura.Id,100,8)),HttpStatusCode.Forbidden,"Registro requiere permiso propio de pagos");
 var permisoVer=(await db.Permisos.SingleAsync(x=>x.Codigo==CatalogoPermisos.PagosProveedorVer)).Id;var permisoCrear=(await db.Permisos.SingleAsync(x=>x.Codigo==CatalogoPermisos.PagosProveedorCrear)).Id;
 db.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisoVer});await db.SaveChangesAsync();
 await Status(await client.GetAsync(pagosUrl+"/opciones"),HttpStatusCode.OK,"Consulta pagos con permiso asignado");
 await Status(await client.PostAsJsonAsync(pagosUrl,Abono(factura.Id,100,8)),HttpStatusCode.Forbidden,"Solo consulta no permite abonar");
 db.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisoCrear});await db.SaveChangesAsync();
 var abono=Abono(factura.Id,100,8);var countAs=await db.AsientosContables.CountAsync();var stockAntes=await db.ExistenciasInventario.SumAsync(x=>x.Cantidad);
 await RevisarPago(abono);Pass(await db.PagosProveedor.CountAsync()==0&&await db.AsientosContables.CountAsync()==countAs,"Vista previa pago no crea asientos ni pagos");
 var respuestasPago=await Task.WhenAll(client.PostAsJsonAsync(pagosUrl,abono),client.PostAsJsonAsync(pagosUrl,abono));Pass(respuestasPago.All(x=>x.IsSuccessStatusCode)&&await db.PagosProveedor.CountAsync()==1,"Confirmación simultánea registra un solo abono");
 var pago=await db.PagosProveedor.AsNoTracking().SingleAsync();Pass(pago.Importe==100&&pago.DeudaCanceladaGtq==750&&pago.SalidaGtq==800&&pago.DiferenciaGtq==50&&pago.CuentaDiferenciaId==perdida.Id,"Abono USD reconoce pérdida cambiaria y valor histórico");
 var dp=await db.DetallesAsiento.Where(x=>x.AsientoContableId==pago.AsientoId).ToListAsync();Pass(dp.Sum(x=>x.Debe)==800&&dp.Sum(x=>x.Haber)==800,"Asiento de abono cuadra en GTQ");
 var histFact=(await client.GetFromJsonAsync<JsonObject>(url))!["items"]!.AsArray().Single(x=>x!["id"]!.GetValue<Guid>()==factura.Id)!;Pass(histFact["pagado"]!.GetValue<decimal>()==100&&histFact["saldoPendiente"]!.GetValue<decimal>()==124,"Facturas muestra abono y saldo parcial");
 var exceso=Abono(factura.Id,125,8,"EXCESO");await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",exceso),HttpStatusCode.Conflict,"No permite sobrepago");
 var invalido=Abono(factura.Id,1.001m,8,"DEC");await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",invalido),HttpStatusCode.BadRequest,"Abono exige centavos");
 invalido=Abono(factura.Id,1,8,"CUENTA");invalido.CuentaSalidaId=bancoUsd.Id;await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",invalido),HttpStatusCode.BadRequest,"No contabiliza banco USD como si fuera GTQ");
 invalido=Abono(factura.Id,1,8,"FECHA");invalido.Fecha=hoy.AddDays(-1);await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",invalido),HttpStatusCode.BadRequest,"No paga antes de la fecha contable de factura");
 var cierre=Abono(factura.Id,124,7,"CIERRE");await RevisarPago(cierre);await Status(await client.PostAsJsonAsync(pagosUrl,cierre),HttpStatusCode.OK,"Cancela saldo restante USD");
 var cierreGuardado=await db.PagosProveedor.AsNoTracking().SingleAsync(x=>x.SolicitudId==cierre.SolicitudId);Pass(cierreGuardado.DeudaCanceladaGtq==930&&cierreGuardado.SalidaGtq==868&&cierreGuardado.DiferenciaGtq==-62&&cierreGuardado.CuentaDiferenciaId==ganancia.Id,"Cancelación reconoce ganancia cambiaria");
 Pass(await db.PagosProveedor.Where(x=>x.FacturaId==factura.Id).SumAsync(x=>x.DeudaCanceladaGtq)==factura.TotalGtq,"Se cancela exactamente el valor contable de la factura");
 var opcionesPago=await client.GetFromJsonAsync<JsonObject>(pagosUrl+"/opciones");Pass(!opcionesPago!["facturas"]!.AsArray().Any(x=>x!["id"]!.GetValue<Guid>()==factura.Id),"Factura pagada deja de estar pendiente");
 await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",Abono(factura.Id,1,7,"OTRO")),HttpStatusCode.Conflict,"Factura cancelada no admite otro pago");
 var pagoGtq=Abono(pc.Id,30,1,"GTQ-1");var revisionVieja=Abono(pc.Id,20,1,"GTQ-2");await RevisarPago(pagoGtq);await RevisarPago(revisionVieja);await Status(await client.PostAsJsonAsync(pagosUrl,pagoGtq),HttpStatusCode.OK,"Abono GTQ registrado");
 await Status(await client.PostAsJsonAsync(pagosUrl,revisionVieja),HttpStatusCode.Conflict,"Cambio de saldo invalida vista previa de otro abono");
 await RevisarPago(revisionVieja);await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,true));await Status(await client.PostAsJsonAsync(pagosUrl,revisionVieja),HttpStatusCode.Conflict,"Período cerrado rechaza pago revisado");await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,false));
 var dupliPago=Abono(pc.Id,1,1,"GTQ-1");await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",dupliPago),HttpStatusCode.Conflict,"No repite comprobante en cuenta de salida");
 var invTasa=Abono(pc.Id,1,7,"GTQ-TASA");await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",invTasa),HttpStatusCode.BadRequest,"Pago GTQ exige tasa uno");
 await Status(await client.GetAsync(pagosUrl.Replace(empresa.Id.ToString(),otra.Id.ToString())),HttpStatusCode.Forbidden,"Pagos respeta empresa de sesión");
 var inexistente=Abono(Guid.NewGuid(),1);await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",inexistente),HttpStatusCode.BadRequest,"Factura ajena o inexistente rechazada");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
 await Status(await client.PatchAsJsonAsync($"/api/empresas/{empresa.Id}/asientos-contables/{pago.AsientoId}/anular",new{motivoAnulacion="Prueba",anuladoPor="admin"}),HttpStatusCode.Conflict,"Asiento de pago no se anula por separado");
 var fallaPago=Abono(pc.Id,1,1,"FALLA-PAGO");await RevisarPago(fallaPago);var antesPagos=await db.PagosProveedor.CountAsync();var antesAsientos=await db.AsientosContables.CountAsync();
 await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER PruebaFalloPago ON PagosProveedor AFTER INSERT AS BEGIN THROW 51011, 'Fallo de prueba al guardar pago', 1; END");
 Pass(!(await client.PostAsJsonAsync(pagosUrl,fallaPago)).IsSuccessStatusCode,"Fallo de persistencia de pago rechazado");Pass(await db.PagosProveedor.CountAsync()==antesPagos&&await db.AsientosContables.CountAsync()==antesAsientos,"Fallo revierte pago y asiento juntos");await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PruebaFalloPago");
 var miniEntrada=await Entrada(.01m,"USD",1.5m);var mini=Datos(miniEntrada,"MINI","Exenta","USD",1.5m);await Revisar(mini);await client.PostAsJsonAsync(url,mini);var miniFactura=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==mini.SolicitudId);
 var mini1=Abono(miniFactura.Id,.01m,1.5m,"MINI-1");await RevisarPago(mini1);(await client.PostAsJsonAsync(pagosUrl,mini1)).EnsureSuccessStatusCode();var mini2=Abono(miniFactura.Id,.01m,1.5m,"MINI-2");await RevisarPago(mini2);(await client.PostAsJsonAsync(pagosUrl,mini2)).EnsureSuccessStatusCode();
 Pass(await db.PagosProveedor.Where(x=>x.FacturaId==miniFactura.Id).SumAsync(x=>x.DeudaCanceladaGtq)==.03m,"Último abono cancela centavo residual exacto");
 Pass(await db.ExistenciasInventario.SumAsync(x=>x.Cantidad)==stockAntes+2,"Pagos no alteran inventario (solo entrada de prueba agrega dos)");
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);await db.RolPermisos.Where(x=>x.RolId==rol.Id&&x.PermisoId==permisoCrear).ExecuteDeleteAsync();await Status(await client.PostAsJsonAsync(pagosUrl,Abono(pc.Id,1,1,"REVOCADO")),HttpStatusCode.Forbidden,"Revocación de permiso de pago aplica inmediatamente");


 var reversUrl=pagosUrl+"/reversiones";
 ReversionPagoRequest Revertir(Guid pagoId)=>new(){SolicitudId=Guid.NewGuid(),PagoId=pagoId,Fecha=hoy,Motivo="Corrección documentada de prueba"};
 async Task RevisarReversion(ReversionPagoRequest rv){var resp=await client.PostAsJsonAsync(reversUrl+"/vista-previa",rv);if(!resp.IsSuccessStatusCode)throw new Exception(await resp.Content.ReadAsStringAsync());rv.HuellaEsperada=(await resp.Content.ReadFromJsonAsync<JsonObject>())!["huella"]!.GetValue<string>();}
 var rv=Revertir(pago.Id);
 await Status(await client.PostAsJsonAsync(reversUrl,rv),HttpStatusCode.Forbidden,"Permiso de pagos no permite revertir");
 client.DefaultRequestHeaders.Authorization=null;await Status(await client.PostAsJsonAsync(reversUrl,rv),HttpStatusCode.Unauthorized,"Reversión anónima rechazada");
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);
 var permisoRevertir=(await db.Permisos.SingleAsync(x=>x.Codigo==CatalogoPermisos.PagosProveedorRevertir)).Id;db.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisoRevertir});await db.SaveChangesAsync();
 var rvMala=Revertir(pago.Id);rvMala.Motivo=" ";await Status(await client.PostAsJsonAsync(reversUrl+"/vista-previa",rvMala),HttpStatusCode.BadRequest,"Reversión exige motivo");
 rvMala=Revertir(pago.Id);rvMala.Fecha=hoy.AddDays(-1);await Status(await client.PostAsJsonAsync(reversUrl+"/vista-previa",rvMala),HttpStatusCode.BadRequest,"Reversión no retrocede antes del pago");
 rvMala=Revertir(pago.Id);rvMala.Fecha=hoy.AddDays(1);await Status(await client.PostAsJsonAsync(reversUrl+"/vista-previa",rvMala),HttpStatusCode.BadRequest,"Reversión no permite fecha futura");
 await Status(await client.PostAsJsonAsync(reversUrl.Replace(empresa.Id.ToString(),otra.Id.ToString()),rv),HttpStatusCode.Forbidden,"Reversión respeta empresa de sesión");
 await Status(await client.PostAsJsonAsync(reversUrl+"/vista-previa",Revertir(Guid.NewGuid())),HttpStatusCode.BadRequest,"Pago ajeno o inexistente rechazado");
 var rvAntesAs=await db.AsientosContables.CountAsync();var rvAntesPagos=await db.PagosProveedor.CountAsync();var rvAntesStock=await db.ExistenciasInventario.SumAsync(x=>x.Cantidad);
 await RevisarReversion(rv);Pass(await db.ReversionesPagoProveedor.CountAsync()==0&&await db.AsientosContables.CountAsync()==rvAntesAs,"Revisar reversión no guarda documentos");
 await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,true));await Status(await client.PostAsJsonAsync(reversUrl,rv),HttpStatusCode.Conflict,"Reversión requiere período abierto");await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,false));
 await db.CuentasContables.Where(x=>x.Id==banco.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Activa,false));await Status(await client.PostAsJsonAsync(reversUrl,rv),HttpStatusCode.Conflict,"Reversión valida cuentas originales activas");await db.CuentasContables.Where(x=>x.Id==banco.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Activa,true));
 rv.Motivo="Otro motivo";await Status(await client.PostAsJsonAsync(reversUrl,rv),HttpStatusCode.Conflict,"Cambio de motivo invalida revisión");await RevisarReversion(rv);
 await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER PruebaFalloReversion ON ReversionesPagoProveedor AFTER INSERT AS BEGIN THROW 51013, 'Fallo simulado', 1; END");Pass(!(await client.PostAsJsonAsync(reversUrl,rv)).IsSuccessStatusCode,"Fallo de persistencia de reversión rechazado");Pass(await db.ReversionesPagoProveedor.CountAsync()==0&&await db.AsientosContables.CountAsync()==rvAntesAs,"Fallo revierte documento y asiento inverso juntos");await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PruebaFalloReversion");
 var rvConcurrentes=await Task.WhenAll(client.PostAsJsonAsync(reversUrl,rv),client.PostAsJsonAsync(reversUrl,rv));Pass(rvConcurrentes.All(x=>x.IsSuccessStatusCode)&&await db.ReversionesPagoProveedor.CountAsync()==1,"Reversión concurrente idempotente");
 var guardadaRv=await db.ReversionesPagoProveedor.AsNoTracking().SingleAsync();var inverso=await db.DetallesAsiento.Where(x=>x.AsientoContableId==guardadaRv.AsientoId).ToListAsync();
 Pass(dp.All(l=>inverso.Any(i=>i.CuentaContableId==l.CuentaContableId&&i.Linea==l.Linea&&i.Debe==l.Haber&&i.Haber==l.Debe&&i.DebeOriginal==l.HaberOriginal&&i.HaberOriginal==l.DebeOriginal)),"Asiento inverso copia exactamente cuentas, importes y diferencial USD");
 Pass(!await db.AsientosContables.Where(x=>x.Id==pago.AsientoId).Select(x=>x.Anulado).SingleAsync()&&await db.PagosProveedor.CountAsync()==rvAntesPagos,"Pago original y asiento permanecen intactos");
 var saldosRv=(await client.GetFromJsonAsync<JsonObject>(url))!["items"]!.AsArray().Single(x=>x!["id"]!.GetValue<Guid>()==factura.Id)!;Pass(saldosRv["saldoPendiente"]!.GetValue<decimal>()==100&&saldosRv["pagado"]!.GetValue<decimal>()==124,"Reversión de abono anterior restaura saldo sin eliminar abonos posteriores");
 var histRv=(await client.GetFromJsonAsync<JsonObject>(pagosUrl))!["items"]!.AsArray().Single(x=>x!["id"]!.GetValue<Guid>()==pago.Id)!;Pass(histRv["reversion"]!["motivo"]!.GetValue<string>()=="Otro motivo"&&histRv["reversion"]!["usuario"]!.GetValue<string>()=="oper","Historial muestra motivo, usuario y reversión");
 await Status(await client.PostAsJsonAsync(reversUrl+"/vista-previa",Revertir(pago.Id)),HttpStatusCode.Conflict,"Pago no se revierte dos veces con otra solicitud");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
 await Status(await client.PatchAsJsonAsync($"/api/empresas/{empresa.Id}/asientos-contables/{guardadaRv.AsientoId}/anular",new{motivoAnulacion="Prueba",anuladoPor="admin"}),HttpStatusCode.Conflict,"Asiento inverso protegido de anulación manual");
 var nuevoPago=Abono(factura.Id,100,7.5m,"REEMPLAZO");await RevisarPago(nuevoPago);await Status(await client.PostAsJsonAsync(pagosUrl,nuevoPago),HttpStatusCode.OK,"Factura permite nuevo pago tras reversión");
 var reemplazo=await db.PagosProveedor.AsNoTracking().SingleAsync(x=>x.SolicitudId==nuevoPago.SolicitudId);Pass(reemplazo.DeudaCanceladaGtq==750&&reemplazo.DiferenciaGtq==0,"Nuevo pago cancela exactamente la deuda restaurada");
 var primerMini=await db.PagosProveedor.AsNoTracking().SingleAsync(x=>x.SolicitudId==mini1.SolicitudId);var rvMini=Revertir(primerMini.Id);await RevisarReversion(rvMini);(await client.PostAsJsonAsync(reversUrl,rvMini)).EnsureSuccessStatusCode();var miniNuevo=Abono(miniFactura.Id,.01m,1.5m,"MINI-REEMPLAZO");await RevisarPago(miniNuevo);(await client.PostAsJsonAsync(pagosUrl,miniNuevo)).EnsureSuccessStatusCode();Pass((await db.PagosProveedor.AsNoTracking().SingleAsync(x=>x.SolicitudId==miniNuevo.SolicitudId)).DeudaCanceladaGtq==.02m,"Reversión de abono con redondeo conserva centavos al repagar");
 var rvGanancia=Revertir(cierreGuardado.Id);await RevisarReversion(rvGanancia);(await client.PostAsJsonAsync(reversUrl,rvGanancia)).EnsureSuccessStatusCode();var idAsGanancia=await db.ReversionesPagoProveedor.Where(x=>x.PagoId==cierreGuardado.Id).Select(x=>x.AsientoId).SingleAsync();Pass(await db.DetallesAsiento.AnyAsync(x=>x.AsientoContableId==idAsGanancia&&x.CuentaContableId==ganancia.Id&&x.Debe==62),"Reversión también deshace la ganancia cambiaria original");
 Pass(await db.ExistenciasInventario.SumAsync(x=>x.Cantidad)==rvAntesStock,"Reversiones no modifican inventario");
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);await db.RolPermisos.Where(x=>x.RolId==rol.Id&&x.PermisoId==permisoRevertir).ExecuteDeleteAsync();await Status(await client.PostAsJsonAsync(reversUrl,Revertir(reemplazo.Id)),HttpStatusCode.Forbidden,"Revocación del permiso de reversión aplica inmediatamente");

 var estadoUrl=$"/api/empresas/{empresa.Id}/estado-proveedor";
 await Status(await client.GetAsync(estadoUrl+"/opciones"),HttpStatusCode.Forbidden,"Estado de cuenta requiere permiso propio");
 client.DefaultRequestHeaders.Authorization=null;await Status(await client.GetAsync(estadoUrl+"/opciones"),HttpStatusCode.Unauthorized,"Estado anónimo rechazado");
 var permisoEstado=await db.Permisos.Where(x=>x.Codigo==CatalogoPermisos.EstadoProveedorVer).Select(x=>x.Id).SingleAsync();db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=permisoEstado});await db.SaveChangesAsync();client.DefaultRequestHeaders.Authorization=new("Bearer",oper);
 await Status(await client.GetAsync(estadoUrl+"/opciones"),HttpStatusCode.OK,"Rol autorizado consulta proveedores");
 string ConsultaEstado(DateOnly inicio,DateOnly fin,string moneda="USD",Guid? proveedorFiltro=null)=>estadoUrl+$"?proveedorId={proveedorFiltro??proveedor.Id}&desde={inicio:yyyy-MM-dd}&hasta={fin:yyyy-MM-dd}&moneda={moneda}";
 var corte=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
 await Status(await client.GetAsync(ConsultaEstado(corte,corte,"EUR")),HttpStatusCode.BadRequest,"Estado rechaza moneda no admitida");
 await Status(await client.GetAsync(ConsultaEstado(corte,corte.AddDays(-1))),HttpStatusCode.BadRequest,"Estado rechaza rango invertido");
 await Status(await client.GetAsync(ConsultaEstado(corte,corte.AddDays(1))),HttpStatusCode.BadRequest,"Estado rechaza corte futuro");
 await Status(await client.GetAsync(ConsultaEstado(corte,corte,"GTQ",Guid.NewGuid())),HttpStatusCode.BadRequest,"Estado rechaza proveedor inexistente");
 await Status(await client.GetAsync(ConsultaEstado(corte,corte).Replace(empresa.Id.ToString(),otra.Id.ToString())),HttpStatusCode.Forbidden,"Estado aísla empresa");
 var estado=(await client.GetFromJsonAsync<JsonObject>(ConsultaEstado(corte,corte)))!;
 decimal DecimalEstado(JsonNode x,string campo)=>decimal.Parse(x[campo]!.GetValue<string>(),System.Globalization.CultureInfo.InvariantCulture);
 var facturasEstado=await db.FacturasCompra.AsNoTracking().Where(x=>x.EmpresaId==empresa.Id&&x.ProveedorId==proveedor.Id&&x.Moneda=="USD").ToListAsync();var idsEstado=facturasEstado.Select(x=>x.Id).ToList();
 var esperadoEstado=facturasEstado.Sum(x=>x.Total)-(await db.PagosProveedor.Where(x=>idsEstado.Contains(x.FacturaId)&&!db.ReversionesPagoProveedor.Any(r=>r.PagoId==x.Id)).SumAsync(x=>(decimal?)x.Importe)??0);
 Pass(DecimalEstado(estado,"saldoFinal")==esperadoEstado,"Estado concilia deuda y reversiones USD sin sumar GTQ");
 var filasEstado=estado["items"]!.AsArray();decimal acumuladoEstado=DecimalEstado(estado,"saldoInicial");foreach(var fila in filasEstado){acumuladoEstado+=DecimalEstado(fila!,"cargo")-DecimalEstado(fila!,"abono");Pass(acumuladoEstado==DecimalEstado(fila!,"saldo"),"Saldo acumulado del movimiento conciliado");}
 Pass(filasEstado.Any(x=>x!["tipo"]!.GetValue<string>()=="Reversión"),"Estado conserva las reversiones como movimientos");
 // Fechas controladas solo en base desechable para comprobar el corte histórico.
 await db.FacturasCompra.Where(x=>x.EmpresaId==empresa.Id).ExecuteUpdateAsync(x=>x.SetProperty(f=>f.FechaContable,corte.AddDays(-1)));
 await db.PagosProveedor.Where(x=>x.EmpresaId==empresa.Id).ExecuteUpdateAsync(x=>x.SetProperty(f=>f.Fecha,corte.AddDays(-1)));
 var antesRv=(await client.GetFromJsonAsync<JsonObject>(ConsultaEstado(corte.AddDays(-1),corte.AddDays(-1))))!;
 var todosPagosEstado=await db.PagosProveedor.Where(x=>idsEstado.Contains(x.FacturaId)).SumAsync(x=>(decimal?)x.Importe)??0;
 Pass(DecimalEstado(antesRv,"saldoFinal")==facturasEstado.Sum(x=>x.Total)-todosPagosEstado,"Corte anterior no aplica reversiones futuras");
 var aperturaEstado=(await client.GetFromJsonAsync<JsonObject>(ConsultaEstado(corte,corte)))!;
 Pass(DecimalEstado(aperturaEstado,"saldoInicial")==DecimalEstado(antesRv,"saldoFinal")&&DecimalEstado(aperturaEstado,"saldoFinal")==esperadoEstado,"Apertura conserva historia fuera del filtro de fechas");
 Pass(aperturaEstado["items"]!.AsArray().All(x=>x!["tipo"]!.GetValue<string>()=="Reversión"),"Filtro de fechas limita movimientos, no saldo inicial");
 await db.RolPermisos.Where(x=>x.RolId==rol.Id&&x.PermisoId==permisoEstado).ExecuteDeleteAsync();await Status(await client.GetAsync(estadoUrl+"/opciones"),HttpStatusCode.Forbidden,"Revocación del permiso del reporte es inmediata");


 var notasUrl=$"/api/empresas/{empresa.Id}/notas-credito-compra";
 await Status(await client.GetAsync(notasUrl),HttpStatusCode.Forbidden,"Notas requieren permiso propio de consulta");await Status(await client.PostAsJsonAsync(notasUrl,new NotaCreditoRequest()),HttpStatusCode.Forbidden,"Notas requieren permiso de creación");client.DefaultRequestHeaders.Authorization=null;await Status(await client.GetAsync(notasUrl),HttpStatusCode.Unauthorized,"Notas anónimas rechazadas");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);var compraNota=Directa("PARA-NOTA");await Revisar(compraNota);(await client.PostAsJsonAsync(url,compraNota)).EnsureSuccessStatusCode();var fn=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==compraNota.SolicitudId);var lns=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.FacturaId==fn.Id).OrderBy(x=>x.Costo).ToListAsync();
 var pagoNota=Abono(fn.Id,fn.Total,1,"PAGO-NOTA");await RevisarPago(pagoNota);(await client.PostAsJsonAsync(pagosUrl,pagoNota)).EnsureSuccessStatusCode();
 NotaCreditoRequest NuevaNota(string numero="1")=>new(){SolicitudId=Guid.NewGuid(),FacturaId=fn.Id,Serie="NC-TEST",Numero=numero,FechaDocumento=hoy,DocumentoRevisado=true,Motivo="Devolución documentada de prueba",Lineas=[new(){LineaId=lns[0].Id,BodegaId=central.Id,Cantidad=1}]};
 async Task RevisarNota(NotaCreditoRequest n){var res=await client.PostAsJsonAsync(notasUrl+"/vista-previa",n);if(!res.IsSuccessStatusCode)throw new Exception(await res.Content.ReadAsStringAsync());n.HuellaEsperada=(await res.Content.ReadFromJsonAsync<JsonObject>())!["huella"]!.GetValue<string>();}
 var notaPrueba=NuevaNota();var cuentaMovAntes=await db.MovimientosInventario.CountAsync();var cantidadAntesNc=await db.ExistenciasInventario.SumAsync(x=>x.Cantidad);var valorAntesNc=await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal);var asientosAntesNc=await db.AsientosContables.CountAsync();await RevisarNota(notaPrueba);Pass(await db.MovimientosInventario.CountAsync()==cuentaMovAntes&&await db.AsientosContables.CountAsync()==asientosAntesNc&&await db.ExistenciasInventario.SumAsync(x=>x.Cantidad)==cantidadAntesNc,"Vista previa de devolución no escribe inventario ni asientos");
 var malaNota=NuevaNota();malaNota.Lineas[0].Cantidad=lns[0].Cantidad+1;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",malaNota),HttpStatusCode.Conflict,"No devuelve más que la factura");malaNota=NuevaNota();malaNota.Lineas[0].BodegaId=vacia.Id;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",malaNota),HttpStatusCode.Conflict,"No devuelve sin existencia en bodega");malaNota=NuevaNota();malaNota.Lineas[0].Cantidad=.5m;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",malaNota),HttpStatusCode.BadRequest,"Devolución respeta unidades enteras");malaNota=NuevaNota();malaNota.Lineas[0].Cantidad=1.00001m;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",malaNota),HttpStatusCode.BadRequest,"Devolución limita cuatro decimales");malaNota=NuevaNota();malaNota.Lineas[0].LineaId=Guid.NewGuid();await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",malaNota),HttpStatusCode.BadRequest,"No admite línea ajena");malaNota=NuevaNota();malaNota.DocumentoRevisado=false;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",malaNota),HttpStatusCode.BadRequest,"Nota requiere revisión documental");
 await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,true));await Status(await client.PostAsJsonAsync(notasUrl,notaPrueba),HttpStatusCode.Conflict,"Período cerrado bloquea devolución");await db.PeriodosContables.Where(x=>x.Id==periodo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cerrado,false));
 notaPrueba.Motivo="Cambió motivo";await Status(await client.PostAsJsonAsync(notasUrl,notaPrueba),HttpStatusCode.Conflict,"Cambio de nota invalida revisión");await RevisarNota(notaPrueba);
 await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER PruebaFalloNota ON NotasCreditoCompra AFTER INSERT AS BEGIN THROW 51099, 'Fallo simulado nota', 1; END");var falloNc=await client.PostAsJsonAsync(notasUrl,notaPrueba);Pass(!falloNc.IsSuccessStatusCode,"Fallo simulado rechaza devolución");Pass(await db.MovimientosInventario.CountAsync()==cuentaMovAntes&&await db.AsientosContables.CountAsync()==asientosAntesNc&&await db.ExistenciasInventario.SumAsync(x=>x.Cantidad)==cantidadAntesNc&&await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal)==valorAntesNc,"Fallo revierte mercancía, costo, asiento y nota juntos");await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PruebaFalloNota");
 var doblesNc=await Task.WhenAll(client.PostAsJsonAsync(notasUrl,notaPrueba),client.PostAsJsonAsync(notasUrl,notaPrueba));Pass(doblesNc.All(x=>x.IsSuccessStatusCode)&&await db.NotasCreditoCompra.CountAsync()==1,"Doble confirmación crea una sola nota");var nc=await db.NotasCreditoCompra.AsNoTracking().SingleAsync();Pass(nc.Neto==10&&nc.Iva==1.2m&&nc.Total==11.2m&&await db.ExistenciasInventario.SumAsync(x=>x.Cantidad)==cantidadAntesNc-1,"Nota parcial conserva IVA separado y reduce una unidad");
 var lineasNc=await db.DetallesAsiento.Where(x=>x.AsientoContableId==nc.AsientoId).ToListAsync();Pass(lineasNc.Sum(x=>x.Debe)==lineasNc.Sum(x=>x.Haber),"Asiento de nota cuadra con diferencia de costo");var invNc=await (from d in db.DetallesAsiento join a in db.AsientosContables on d.AsientoContableId equals a.Id where d.CuentaContableId==invId&&!a.Anulado select d.Debe-d.Haber).SumAsync();Pass(invNc==decimal.Round(await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal),2),"Inventario y contabilidad concilian tras devolución");
 var histNc=(await client.GetFromJsonAsync<JsonObject>(url))!["items"]!.AsArray().Single(x=>x!["id"]!.GetValue<Guid>()==fn.Id)!;Pass(histNc["saldoPendiente"]!.GetValue<decimal>()==-11.2m,"Factura pagada conserva saldo a favor tras nota");await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",Abono(fn.Id,1,1,"SOBREPAGO-NC")),HttpStatusCode.Conflict,"No paga una factura con saldo a favor");
 var dupNc=NuevaNota("0001");await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",dupNc),HttpStatusCode.Conflict,"Serie y número de nota normalizados no se duplican");
 var restoNc=NuevaNota("2");restoNc.Lineas=[new(){LineaId=lns[0].Id,BodegaId=central.Id,Cantidad=2},new(){LineaId=lns[1].Id,BodegaId=tienda.Id,Cantidad=2}];await RevisarNota(restoNc);(await client.PostAsJsonAsync(notasUrl,restoNc)).EnsureSuccessStatusCode();Pass(await db.NotasCreditoCompra.SumAsync(x=>x.Total)==fn.Total,"Devoluciones parciales completan total e IVA exactos");await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",NuevaNota("3")),HttpStatusCode.Conflict,"Factura devuelta no admite devolver nuevamente");
 var estadoNc=(await client.GetFromJsonAsync<JsonObject>(estadoUrl+$"?proveedorId={proveedor.Id}&desde={hoy:yyyy-MM-dd}&hasta={hoy:yyyy-MM-dd}&moneda=GTQ"))!;Pass(estadoNc["items"]!.AsArray().Count(x=>x!["tipo"]!.GetValue<string>()=="Nota de crédito")==2&&estadoNc["pendientes"]!.AsArray().Any(x=>x!["referencia"]!.GetValue<string>()==fn.Referencia&&DecimalEstado(x!,"saldo")==-fn.Total),"Estado de cuenta incluye notas y saldo a favor");
 await Status(await client.PatchAsJsonAsync($"/api/empresas/{empresa.Id}/asientos-contables/{nc.AsientoId}/anular",new{motivoAnulacion="No permitido",anuladoPor="admin"}),HttpStatusCode.Conflict,"Asiento de nota protegido de anulación aislada");
 var ncUsdCompra=Directa("NOTA-USD","USD",7.5m);await Revisar(ncUsdCompra);(await client.PostAsJsonAsync(url,ncUsdCompra)).EnsureSuccessStatusCode();var fnUsd=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==ncUsdCompra.SolicitudId);var lu=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.FacturaId==fnUsd.Id).OrderBy(x=>x.Costo).FirstAsync();var ncUsd=NuevaNota("4");ncUsd.FacturaId=fnUsd.Id;ncUsd.Lineas=[new(){LineaId=lu.Id,BodegaId=central.Id,Cantidad=1}];await RevisarNota(ncUsd);(await client.PostAsJsonAsync(notasUrl,ncUsd)).EnsureSuccessStatusCode();var guardadaUsd=await db.NotasCreditoCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==ncUsd.SolicitudId);Pass(guardadaUsd.Total==11.2m&&guardadaUsd.TotalGtq==84,"Nota USD conserva tasa original e IVA");var abonoTrasNc=Abono(fnUsd.Id,fnUsd.Total-guardadaUsd.Total,7.5m,"PAGO-TRAS-NC");await RevisarPago(abonoTrasNc);(await client.PostAsJsonAsync(pagosUrl,abonoTrasNc)).EnsureSuccessStatusCode();Pass((await db.PagosProveedor.AsNoTracking().SingleAsync(x=>x.SolicitudId==abonoTrasNc.SolicitudId)).DeudaCanceladaGtq==fnUsd.TotalGtq-guardadaUsd.TotalGtq,"Pago cancela deuda neta de la nota USD");
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);var permisoNcVer=(await db.Permisos.SingleAsync(x=>x.Codigo==CatalogoPermisos.NotasCreditoVer)).Id;db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=permisoNcVer});await db.SaveChangesAsync();await Status(await client.GetAsync(notasUrl),HttpStatusCode.OK,"Rol consulta notas con permiso");await Status(await client.PostAsJsonAsync(notasUrl,NuevaNota("5")),HttpStatusCode.Forbidden,"Solo consulta no permite crear notas");

 var permisoNcCrear=(await db.Permisos.SingleAsync(x=>x.Codigo==CatalogoPermisos.NotasCreditoCrear)).Id;db.RolPermisos.Add(new(){RolId=rol.Id,PermisoId=permisoNcCrear});await db.SaveChangesAsync();var rolNota=NuevaNota("6");rolNota.FacturaId=fnUsd.Id;rolNota.Lineas=[new(){LineaId=lu.Id,BodegaId=central.Id,Cantidad=1}];await RevisarNota(rolNota);await Status(await client.PostAsJsonAsync(notasUrl.Replace(empresa.Id.ToString(),otra.Id.ToString()),rolNota),HttpStatusCode.Forbidden,"Nota respeta aislamiento de empresa");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);await Entrada(1);client.DefaultRequestHeaders.Authorization=new("Bearer",oper);await Status(await client.PostAsJsonAsync(notasUrl,rolNota),HttpStatusCode.Conflict,"Cambio de stock invalida revisión de devolución");await RevisarNota(rolNota);await Status(await client.PostAsJsonAsync(notasUrl,rolNota),HttpStatusCode.OK,"Rol autorizado registra nota");await db.RolPermisos.Where(x=>x.RolId==rol.Id&&x.PermisoId==permisoNcCrear).ExecuteDeleteAsync();await Status(await client.PostAsJsonAsync(notasUrl,NuevaNota("7")),HttpStatusCode.Forbidden,"Revocación de creación de notas aplica inmediatamente");
 client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
 foreach(var tratamientoNota in new[]{"Pequeno","Exenta"}){var cn=Directa("NC-"+tratamientoNota);cn.Tratamiento=tratamientoNota;cn.CreditoFiscalConfirmado=false;cn.CuentaIvaId=null;cn.MotivoFiscal="Documento fiscal revisado";await Revisar(cn);(await client.PostAsJsonAsync(url,cn)).EnsureSuccessStatusCode();var fnc=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==cn.SolicitudId);var lnc=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.FacturaId==fnc.Id).OrderBy(x=>x.Costo).FirstAsync();var rn=NuevaNota(tratamientoNota=="Pequeno"?"8":"9");rn.FacturaId=fnc.Id;rn.Lineas=[new(){LineaId=lnc.Id,BodegaId=central.Id,Cantidad=1}];await RevisarNota(rn);(await client.PostAsJsonAsync(notasUrl,rn)).EnsureSuccessStatusCode();var nd=await db.NotasCreditoCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==rn.SolicitudId);Pass(nd.Iva==0&&nd.IvaGtq==0&&nd.Total==nd.Neto,"Nota "+tratamientoNota+" no genera IVA");}
 Pass(!(await db.DetallesAsiento.GroupBy(x=>x.AsientoContableId).Select(g=>new{Debe=g.Sum(x=>x.Debe),Haber=g.Sum(x=>x.Haber)}).AnyAsync(x=>x.Debe!=x.Haber)),"Todos los asientos siguen cuadrados tras notas");

 // No physical movement: inventory allocation is explicit and audited.
 var dsCompra=Directa("DESCUENTOS");await Revisar(dsCompra);(await client.PostAsJsonAsync(url,dsCompra)).EnsureSuccessStatusCode();var dsFactura=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==dsCompra.SolicitudId);var dsLinea=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.FacturaId==dsFactura.Id).OrderBy(x=>x.Costo).FirstAsync();
 NotaCreditoRequest Descuento(string num="101")=>new(){SolicitudId=Guid.NewGuid(),FacturaId=dsFactura.Id,Serie="DS",Numero=num,FechaDocumento=hoy,Motivo="Descuento documentado sobre compra",DocumentoRevisado=true,Tratamiento="Descuento",Lineas=[new(){LineaId=dsLinea.Id,Neto=6,ReduccionInventarioGtq=4}]};
 var ds=Descuento();var dsMov=await db.MovimientosInventario.CountAsync();var dsStock=await db.ExistenciasInventario.SumAsync(x=>x.Cantidad);var dsValor=await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal);var dsNotas=await db.NotasCreditoCompra.CountAsync();
 await RevisarNota(ds);Pass(await db.NotasCreditoCompra.CountAsync()==dsNotas&&await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal)==dsValor,"Vista previa sin cantidad no escribe");
 var dsMalo=Descuento();dsMalo.Lineas[0].ReduccionInventarioGtq=7;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",dsMalo),HttpStatusCode.Conflict,"No asigna a inventario más que el descuento");dsMalo=Descuento();dsMalo.Lineas[0].Cantidad=1;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",dsMalo),HttpStatusCode.BadRequest,"Descuento no acepta cantidades físicas");dsMalo=Descuento();dsMalo.Lineas[0].Neto=0.001m;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",dsMalo),HttpStatusCode.BadRequest,"Importe de nota limita centavos");
 await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER PruebaFalloDescuento ON NotasCreditoCompra AFTER INSERT AS BEGIN THROW 51099, 'Fallo descuento', 1; END");Pass(!(await client.PostAsJsonAsync(notasUrl,ds)).IsSuccessStatusCode,"Fallo de nota sin cantidad rechazado");Pass(await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal)==dsValor&&await db.NotasCreditoCompra.CountAsync()==dsNotas,"Fallo revierte valoración sin cantidad");await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PruebaFalloDescuento");
 var dsDobles=await Task.WhenAll(client.PostAsJsonAsync(notasUrl,ds),client.PostAsJsonAsync(notasUrl,ds));Pass(dsDobles.All(x=>x.IsSuccessStatusCode)&&await db.NotasCreditoCompra.CountAsync()==dsNotas+1,"Descuento concurrente idempotente");
 Pass(await db.MovimientosInventario.CountAsync()==dsMov&&await db.ExistenciasInventario.SumAsync(x=>x.Cantidad)==dsStock&&await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal)==dsValor-4,"Descuento reduce valor, conserva unidades e historial físico");
 var dsNota=await db.NotasCreditoCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==ds.SolicitudId);var dsAudit=await db.LineasNotaCreditoCompra.AsNoTracking().SingleAsync(x=>x.NotaId==dsNota.Id);Pass(dsAudit.MovimientoId==null&&dsAudit.Cantidad==0&&dsAudit.ValorAnterior-dsAudit.ValorNuevo==4&&dsNota.Iva==.72m,"Descuento conserva auditoría e IVA separado");
 var dsAsiento=await db.DetallesAsiento.Where(x=>x.AsientoContableId==dsNota.AsientoId).ToListAsync();Pass(dsAsiento.Single(x=>x.CuentaContableId==invId).Haber==4&&dsAsiento.Single(x=>x.CuentaContableId==cuentas.Single(c=>c.Codigo=="5.1").Id).Haber==2,"Distribución explícita entre inventario y costo");
 var dsLedger=await (from d in db.DetallesAsiento join a in db.AsientosContables on d.AsientoContableId equals a.Id where d.CuentaContableId==invId&&!a.Anulado select d.Debe-d.Haber).SumAsync();Pass(dsLedger==decimal.Round(await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal),2),"Valoración y mayor concilian después de descuento");
 var dsConsulta=(await client.GetFromJsonAsync<JsonObject>($"/api/empresas/{empresa.Id}/inventario-valoracion?articuloId={articulo.Id}&pagina=1"))!;Pass(dsConsulta["descuentos"]!.AsArray().Any(x=>x!["serie"]!.GetValue<string>()=="DS"),"Consulta de valoración muestra auditoría del descuento");
 var bn=Descuento("102");bn.Tratamiento="Bonificacion";bn.CuentaBonificacionId=cuentas.Single(x=>x.Codigo=="6.1").Id;bn.Lineas[0].ReduccionInventarioGtq=0;await RevisarNota(bn);(await client.PostAsJsonAsync(notasUrl,bn)).EnsureSuccessStatusCode();Pass(await db.MovimientosInventario.CountAsync()==dsMov&&await db.ValoracionesInventario.SumAsync(x=>x.ValorTotal)==dsValor-4,"Bonificación comercial conserva inventario y cantidades");
 var bnNota=await db.NotasCreditoCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==bn.SolicitudId);Pass(await db.DetallesAsiento.AnyAsync(x=>x.AsientoContableId==bnNota.AsientoId&&x.CuentaContableId==bn.CuentaBonificacionId&&x.Haber==6),"Bonificación reduce la cuenta seleccionada");
 var bnMala=Descuento("103");bnMala.Tratamiento="Bonificacion";bnMala.Lineas[0].ReduccionInventarioGtq=0;bnMala.CuentaBonificacionId=invId;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",bnMala),HttpStatusCode.BadRequest,"Bonificación rechaza cuenta de inventario");
 var dsRet=Descuento("104");dsRet.Tratamiento="Devolucion";dsRet.Lineas=[new(){LineaId=dsLinea.Id,Cantidad=1,BodegaId=central.Id}];await RevisarNota(dsRet);(await client.PostAsJsonAsync(notasUrl,dsRet)).EnsureSuccessStatusCode();Pass((await db.NotasCreditoCompra.SingleAsync(x=>x.SolicitudId==dsRet.SolicitudId)).Neto==6,"Devolución posterior descuenta las notas anteriores");
 var dsResto=Descuento("105");dsResto.Tratamiento="Devolucion";dsResto.Lineas=[new(){LineaId=dsLinea.Id,Cantidad=2,BodegaId=central.Id}];await RevisarNota(dsResto);(await client.PostAsJsonAsync(notasUrl,dsResto)).EnsureSuccessStatusCode();Pass(await db.LineasNotaCreditoCompra.Where(x=>x.LineaFacturaId==dsLinea.Id).SumAsync(x=>x.Neto)==dsLinea.Neto,"Notas y devoluciones no superan neto de línea");await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",Descuento("106")),HttpStatusCode.Conflict,"Línea acreditada no admite nuevos descuentos");
 var usDesc=Descuento("107");usDesc.FacturaId=fnUsd.Id;var usLinea=await db.LineasFacturaCompra.AsNoTracking().Where(x=>x.FacturaId==fnUsd.Id).OrderByDescending(x=>x.Costo).FirstAsync();usDesc.Lineas=[new(){LineaId=usLinea.Id,Neto=2,ReduccionInventarioGtq=10}];await RevisarNota(usDesc);(await client.PostAsJsonAsync(notasUrl,usDesc)).EnsureSuccessStatusCode();var usNota=await db.NotasCreditoCompra.SingleAsync(x=>x.SolicitudId==usDesc.SolicitudId);Pass(usNota.NetoGtq==15&&usNota.TotalGtq==16.80m,"Descuento USD usa tasa histórica y conserva impuestos");

 var st=Descuento("109");st.FacturaId=fnUsd.Id;st.Lineas=[new(){LineaId=usLinea.Id,Neto=1,ReduccionInventarioGtq=0}];await RevisarNota(st);await Entrada(1);await Status(await client.PostAsJsonAsync(notasUrl,st),HttpStatusCode.Conflict,"Cambio de existencias invalida descuento revisado");
 var existGuardadas=await db.ExistenciasInventario.AsNoTracking().Where(x=>x.ArticuloId==articulo.Id).ToListAsync();var valorGuardado=await db.ValoracionesInventario.AsNoTracking().SingleAsync(x=>x.ArticuloId==articulo.Id);
 await db.ExistenciasInventario.Where(x=>x.ArticuloId==articulo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cantidad,0m));await db.ValoracionesInventario.Where(x=>x.ArticuloId==articulo.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.CantidadValorada,0m).SetProperty(y=>y.ValorTotal,0m));st.Lineas[0].ReduccionInventarioGtq=1;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",st),HttpStatusCode.Conflict,"Sin existencias no asigna descuento a inventario");st.Lineas[0].ReduccionInventarioGtq=0;await Status(await client.PostAsJsonAsync(notasUrl+"/vista-previa",st),HttpStatusCode.OK,"Sin existencias permite descuento íntegro a costo");
 foreach(var e in existGuardadas)await db.ExistenciasInventario.Where(x=>x.EmpresaId==e.EmpresaId&&x.ArticuloId==e.ArticuloId&&x.BodegaId==e.BodegaId).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.Cantidad,e.Cantidad));await db.ValoracionesInventario.Where(x=>x.Id==valorGuardado.Id).ExecuteUpdateAsync(x=>x.SetProperty(y=>y.CantidadValorada,valorGuardado.CantidadValorada).SetProperty(y=>y.ValorTotal,valorGuardado.ValorTotal));
 client.DefaultRequestHeaders.Authorization=new("Bearer",oper);await Status(await client.PostAsJsonAsync(notasUrl,Descuento("108")),HttpStatusCode.Forbidden,"Descuento sin permiso de creación rechazado");client.DefaultRequestHeaders.Authorization=new("Bearer",admin);
 Pass(!(await db.DetallesAsiento.GroupBy(x=>x.AsientoContableId).Select(g=>new{Debe=g.Sum(x=>x.Debe),Haber=g.Sum(x=>x.Haber)}).AnyAsync(x=>x.Debe!=x.Haber)),"Todos los asientos cuadrados con modalidades sin cantidad");
 // Complete purchase cycle through the HTTP endpoints, on this disposable database.
 var cicloAntCuenta=new CuentaContable{EmpresaId=empresa.Id,Codigo="1.1.6.1",Nombre="Anticipos proveedores GTQ",Tipo=TipoCuenta.Activo};db.CuentasContables.Add(cicloAntCuenta);await db.SaveChangesAsync();
 var cicloAcUrl=$"/api/empresas/{empresa.Id}/anticipos-proveedor";var cicloStock=await Saldo(central.Id);var cicloBanco=await db.DetallesAsiento.Where(x=>x.CuentaContableId==banco.Id).SumAsync(x=>x.Debe-x.Haber);
 var cicloAc=new SistemaContable.Api.DTOs.Compras.AnticipoProveedorRequest{SolicitudId=Guid.NewGuid(),ProveedorId=proveedor.Id,CuentaAnticipoId=cicloAntCuenta.Id,CuentaSalidaId=banco.Id,Fecha=hoy,Importe=40,Referencia="CICLO-ANTICIPO-40"};
 var cicloPrev=await client.PostAsJsonAsync(cicloAcUrl+"/vista-previa",cicloAc);cicloPrev.EnsureSuccessStatusCode();cicloAc.HuellaEsperada=(await cicloPrev.Content.ReadFromJsonAsync<JsonObject>())!["huella"]!.GetValue<string>();await Status(await client.PostAsJsonAsync(cicloAcUrl,cicloAc),HttpStatusCode.OK,"Ciclo completo: anticipo proveedor Q40");
 var cicloAnt=await db.AnticiposProveedor.AsNoTracking().SingleAsync(x=>x.SolicitudId==cicloAc.SolicitudId);Pass(await Saldo(central.Id)==cicloStock,"Anticipo no mueve mercancía");
 var cicloCompra=Directa("CICLO-COMPRA-112");cicloCompra.Entradas=[new(){ArticuloId=articulo.Id,BodegaId=central.Id,Cantidad=2,Costo=50}];await Revisar(cicloCompra);await Status(await client.PostAsJsonAsync(url,cicloCompra),HttpStatusCode.OK,"Ciclo completo: compra con entrada de dos unidades");var cicloFactura=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==cicloCompra.SolicitudId);Pass(cicloFactura.Neto==100&&cicloFactura.Iva==12&&cicloFactura.Total==112&&await Saldo(central.Id)==cicloStock+2,"Compra Q112 separa IVA Q12 y suma exactamente dos unidades");
 var cicloAplicar=new SistemaContable.Api.DTOs.Compras.AplicacionAnticipoRequest{SolicitudId=Guid.NewGuid(),AnticipoId=cicloAnt.Id,FacturaId=cicloFactura.Id,Fecha=hoy,Importe=40};var cicloAppPrev=await client.PostAsJsonAsync(cicloAcUrl+"/aplicaciones/vista-previa",cicloAplicar);cicloAppPrev.EnsureSuccessStatusCode();cicloAplicar.HuellaEsperada=(await cicloAppPrev.Content.ReadFromJsonAsync<JsonObject>())!["huella"]!.GetValue<string>();await Status(await client.PostAsJsonAsync(cicloAcUrl+"/aplicaciones",cicloAplicar),HttpStatusCode.OK,"Ciclo completo: aplica anticipo Q40");Pass((await SaldosCompra.Consultar(db,empresa.Id).SingleAsync(x=>x.Id==cicloFactura.Id)).Pendiente==72,"Aplicar anticipo deja deuda Q72");
 var cicloPago=Abono(cicloFactura.Id,72,1,"CICLO-PAGO-72");await RevisarPago(cicloPago);await Status(await client.PostAsJsonAsync(pagosUrl,cicloPago),HttpStatusCode.OK,"Ciclo completo: paga saldo Q72");Pass((await SaldosCompra.Consultar(db,empresa.Id).SingleAsync(x=>x.Id==cicloFactura.Id)).Pendiente==0,"Anticipo y pago liquidan exactamente la compra");Pass(await db.DetallesAsiento.Where(x=>x.CuentaContableId==banco.Id).SumAsync(x=>x.Debe-x.Haber)==cicloBanco-112,"Banco registra Q112 de salida, sin duplicar anticipo");
 var cicloLinea=await db.LineasFacturaCompra.AsNoTracking().SingleAsync(x=>x.FacturaId==cicloFactura.Id);var cicloNota=NuevaNota("9001");cicloNota.FacturaId=cicloFactura.Id;cicloNota.Lineas=[new(){LineaId=cicloLinea.Id,BodegaId=central.Id,Cantidad=1}];await RevisarNota(cicloNota);await Status(await client.PostAsJsonAsync(notasUrl,cicloNota),HttpStatusCode.OK,"Ciclo completo: devuelve una unidad al proveedor");var cicloNc=await db.NotasCreditoCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==cicloNota.SolicitudId);Pass(cicloNc.Neto==50&&cicloNc.Iva==6&&cicloNc.Total==56&&await Saldo(central.Id)==cicloStock+1,"Devolución Q56 resta una unidad y revierte IVA Q6");Pass((await SaldosCompra.Consultar(db,empresa.Id).SingleAsync(x=>x.Id==cicloFactura.Id)).Pendiente==-56,"Compra pagada con devolución genera Q56 a favor con proveedor");
 Pass(await db.DetallesAsiento.Where(x=>x.CuentaContableId==banco.Id).SumAsync(x=>x.Debe-x.Haber)==cicloBanco-112,"Nota de proveedor no simula devolución de efectivo");Pass(!(await db.DetallesAsiento.GroupBy(x=>x.AsientoContableId).Select(g=>new{Debe=g.Sum(x=>x.Debe),Haber=g.Sum(x=>x.Haber)}).AnyAsync(x=>x.Debe!=x.Haber)),"Ciclo completo conserva todos los asientos cuadrados");
 var chequeCompra=Directa("CHEQUE-COMPRA");await Revisar(chequeCompra);(await client.PostAsJsonAsync(url,chequeCompra)).EnsureSuccessStatusCode();
 var chequeFactura=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.SolicitudId==chequeCompra.SolicitudId);
 foreach(var metodo in new[]{"Cheque","Deposito","Transferencia"}){
 var pagoBanco=Abono(chequeFactura.Id,1,1,"PRUEBA-"+metodo);pagoBanco.Metodo=metodo;
 await RevisarPago(pagoBanco);await Status(await client.PostAsJsonAsync(pagosUrl,pagoBanco),HttpStatusCode.OK,"Pago bancario: "+metodo);
 await Status(await client.PostAsJsonAsync(pagosUrl,pagoBanco),HttpStatusCode.OK,"Reintento sin duplicar: "+metodo);
 Pass(await db.PagosProveedor.CountAsync(x=>x.SolicitudId==pagoBanco.SolicitudId)==1,"Una salida por solicitud "+metodo);
 }
 Pass((await SaldosCompra.Consultar(db,empresa.Id).SingleAsync(x=>x.Id==chequeFactura.Id)).Pendiente==chequeFactura.Total-3,"Tres medios bancarios reducen exactamente Q3 de deuda");
 var chequeVacio=Abono(chequeFactura.Id,1,1,"");chequeVacio.Metodo="Cheque";await Status(await client.PostAsJsonAsync(pagosUrl+"/vista-previa",chequeVacio),HttpStatusCode.BadRequest,"Cheque sin número rechazado");
 var historialCheques=(await client.GetFromJsonAsync<JsonObject>(pagosUrl))!["items"]!.AsArray();Pass(historialCheques.Any(x=>x!["metodo"]!.GetValue<string>()=="Cheque"&&x["referencia"]!.GetValue<string>()=="PRUEBA-CHEQUE"),"Historial conserva número de cheque para comprobante");
 Console.WriteLine($"COMPLETADO: {passed} comprobaciones de facturas de compra.");
}
finally{await app.StopAsync();await db.Database.EnsureDeletedAsync();}

