using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Compras;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Compras;
using SistemaContable.Api.Services.Seguridad;

// Solo una base nueva y aleatoria, nunca la conexión de la aplicación.
var nombre = "SistemaContable_AnticiposTests_" + Guid.NewGuid().ToString("N");
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB", InitialCatalog = nombre, IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 5 }.ConnectionString;
var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options;
await using var db = new ApplicationDbContext(options);
var servicio = new AnticiposProveedorService(db);
int passed = 0;
void Pass(bool ok, string caso) { if (!ok) throw new Exception(caso); Console.WriteLine($"PASS {++passed}: {caso}"); }
async Task Rechazo(Func<Task<object>> f, string caso) { try { await f(); } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { Pass(true, caso); return; } throw new Exception("Se aceptó: " + caso); }
string Huella(object o) => JsonSerializer.SerializeToElement(o).GetProperty("huella").GetString()!;
var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6)); var fecha = hoy.AddDays(-2);
bool creada = false;
try
{
    await db.Database.MigrateAsync(); creada = true;
    Pass(!db.Database.HasPendingModelChanges(), "Migración y modelo coinciden");
    var empresa = new Empresa { Nombre = "Anticipos pruebas" }; var otra = new Empresa { Nombre = "Ajena" };
    var usuario = new Usuario { Nombre = "Prueba", NombreUsuario = "admin", PasswordHash = "Prueba aislada", Activo = true };
    var proveedor = new Proveedor { EmpresaId = empresa.Id, Codigo = "P1", Nombre = "Proveedor prueba", Activo = true };
    var proveedor2 = new Proveedor { EmpresaId = empresa.Id, Codigo = "P2", Nombre = "Otro proveedor", Activo = true };
    var banco = new CuentaContable { EmpresaId = empresa.Id, Codigo = "1.1.2.1", Nombre = "Banco GTQ", Tipo = TipoCuenta.Activo };
    var anticipoGtq = new CuentaContable { EmpresaId = empresa.Id, Codigo = "1.1.6.1", Nombre = "Anticipos GTQ", Tipo = TipoCuenta.Activo };
    var anticipoUsd = new CuentaContable { EmpresaId = empresa.Id, Codigo = "1.1.6.2", Nombre = "Anticipos USD", Tipo = TipoCuenta.Activo };
    var cxp = new CuentaContable { EmpresaId = empresa.Id, Codigo = "2.1", Nombre = "Cuentas por pagar", Tipo = TipoCuenta.Pasivo };
    var perdida = new CuentaContable { EmpresaId = empresa.Id, Codigo = "6.2", Nombre = "Pérdida", Tipo = TipoCuenta.Gasto };
    var ganancia = new CuentaContable { EmpresaId = empresa.Id, Codigo = "4.3", Nombre = "Ganancia", Tipo = TipoCuenta.Ingreso };
    var periodo = new PeriodoContable { EmpresaId = empresa.Id, Anio = hoy.Year, Mes = hoy.Month, FechaInicio = fecha.AddDays(-30), FechaFin = hoy.AddDays(30) };
    db.AddRange(empresa, otra, usuario, proveedor, proveedor2, banco, anticipoGtq, anticipoUsd, cxp, perdida, ganancia, periodo); await db.SaveChangesAsync();
    AnticipoProveedorRequest Datos(string referencia, decimal importe = 100, string moneda = "GTQ", decimal tasa = 1) => new() { SolicitudId = Guid.NewGuid(), ProveedorId = proveedor.Id, Fecha = fecha, Moneda = moneda, TipoCambio = tasa, Importe = importe, Referencia = referencia, CuentaAnticipoId = moneda == "GTQ" ? anticipoGtq.Id : anticipoUsd.Id, CuentaSalidaId = banco.Id };
    async Task<AnticipoProveedor> Registrar(AnticipoProveedorRequest p) { p.HuellaEsperada = Huella(await servicio.Registrar(empresa.Id, usuario.Id, p, false, default)); await servicio.Registrar(empresa.Id, usuario.Id, p, true, default); return await db.AnticiposProveedor.AsNoTracking().SingleAsync(x => x.SolicitudId == p.SolicitudId); }
    var datos = Datos("ANT-1", 150);
    await Rechazo(() => servicio.Registrar(empresa.Id, usuario.Id, datos, true, default), "Confirmación sin revisión rechazada");
    datos.HuellaEsperada = Huella(await servicio.Registrar(empresa.Id, usuario.Id, datos, false, default));
    Pass(await db.AnticiposProveedor.CountAsync() == 0 && await db.AsientosContables.CountAsync() == 0, "Vista previa sin efectos");
    await servicio.Registrar(empresa.Id, usuario.Id, datos, true, default);
    var a1 = await db.AnticiposProveedor.AsNoTracking().SingleAsync();
    Pass(await db.FacturasCompra.CountAsync() == 0 && await db.PagosProveedor.CountAsync() == 0, "Registro sin factura ni pago ficticio");
    var lineas = await db.DetallesAsiento.Where(x => x.AsientoContableId == a1.AsientoId).ToListAsync();
    Pass(lineas.Single(x => x.CuentaContableId == anticipoGtq.Id).Debe == 150 && lineas.Single(x => x.CuentaContableId == banco.Id).Haber == 150, "Registro activo contra banco");
    await servicio.Registrar(empresa.Id, usuario.Id, datos, true, default);
    Pass(await db.AnticiposProveedor.CountAsync() == 1, "Reintento idempotente registro");
    datos.Importe = 151; await Rechazo(() => servicio.Registrar(empresa.Id, usuario.Id, datos, true, default), "Solicitud reutilizada con datos diferentes"); datos.Importe = 150;
    await Rechazo(() => servicio.Registrar(empresa.Id, usuario.Id, Datos("ANT-1"), false, default), "Comprobante duplicado rechazado");
    var invalido = Datos("INV"); invalido.CuentaAnticipoId = banco.Id; await Rechazo(() => servicio.Registrar(empresa.Id, usuario.Id, invalido, false, default), "Activo genérico no puede representar anticipo");
    var a2 = await Registrar(Datos("ANT-2", 100));
    async Task<FacturaCompra> Factura(string referencia, decimal total, string moneda = "GTQ", decimal gtq = 0, Guid? prov = null)
    {
        var max = await db.AsientosContables.MaxAsync(a => a.Numero);
        var asiento = new AsientoContable { EmpresaId = empresa.Id, Numero = max + 1, PeriodoContableId = periodo.Id, Fecha = fecha, Concepto = referencia, Moneda = "GTQ", TipoCambio = 1 };
        var f = new FacturaCompra { EmpresaId = empresa.Id, ProveedorId = prov ?? proveedor.Id, ProveedorNombre = "Proveedor", Referencia = referencia, Fecha = fecha, FechaContable = fecha, Vencimiento = hoy, Total = total, TotalGtq = gtq == 0 ? total : gtq, Moneda = moneda, TipoCambio = moneda == "GTQ" ? 1 : 7.5m, AsientoId = asiento.Id, CuentaProveedorId = cxp.Id, SolicitudId = Guid.NewGuid() };
        db.AddRange(asiento, f); await db.SaveChangesAsync(); return f;
    }
    var f1 = await Factura("F1", 120); var f2 = await Factura("F2", 80); var ajena = await Factura("F3", 20, prov: proveedor2.Id);
    AplicacionAnticipoRequest Aplicacion(AnticipoProveedor a, FacturaCompra f, decimal importe) => new() { SolicitudId = Guid.NewGuid(), AnticipoId = a.Id, FacturaId = f.Id, Fecha = hoy.AddDays(-1), Importe = importe };
    async Task<AplicacionAnticipoProveedor> Aplicar(AplicacionAnticipoRequest p) { p.HuellaEsperada = Huella(await servicio.Aplicar(empresa.Id, usuario.Id, p, false, default)); await servicio.Aplicar(empresa.Id, usuario.Id, p, true, default); return await db.AplicacionesAnticipoProveedor.AsNoTracking().SingleAsync(a => a.SolicitudId == p.SolicitudId); }
    await Rechazo(() => servicio.Aplicar(empresa.Id, usuario.Id, Aplicacion(a1, ajena, 1), false, default), "Proveedor ajeno rechazado");
    await Rechazo(() => servicio.Aplicar(otra.Id, usuario.Id, Aplicacion(a1, f1, 1), false, default), "Empresa ajena rechazada");
    var stale = Aplicacion(a1, f1, 50); stale.HuellaEsperada = Huella(await servicio.Aplicar(empresa.Id, usuario.Id, stale, false, default));
    var p1 = Aplicacion(a1, f1, 70); var x1 = await Aplicar(p1);
    await Rechazo(() => servicio.Aplicar(empresa.Id, usuario.Id, stale, true, default), "Huella vencida por cambio de saldos");
    await servicio.Aplicar(empresa.Id, usuario.Id, p1, true, default);
    Pass(await db.AplicacionesAnticipoProveedor.CountAsync() == 1, "Reintento idempotente aplicación");
    var x2 = await Aplicar(Aplicacion(a2, f1, 50)); var x3 = await Aplicar(Aplicacion(a1, f2, 80));
    Pass((await SaldosCompra.Consultar(db, empresa.Id).SingleAsync(f => f.Id == f1.Id)).Pendiente == 0, "Varios anticipos cancelan una factura");
    Pass((await SaldosCompra.Consultar(db, empresa.Id).SingleAsync(f => f.Id == f2.Id)).Pendiente == 0, "Un anticipo aplicado a varias facturas");
    await Rechazo(() => servicio.Aplicar(empresa.Id, usuario.Id, Aplicacion(a1, f2, 1), false, default), "Anticipo agotado y factura liquidada rechazados");
    var revertir = new ReversionAnticipoRequest { SolicitudId = Guid.NewGuid(), AnticipoId = a1.Id, Fecha = hoy, Motivo = "Corrección" };
    await Rechazo(() => servicio.Revertir(empresa.Id, usuario.Id, revertir, false, default), "Registro con aplicaciones vigentes no se revierte");
    async Task Revertir(ReversionAnticipoRequest p) { p.HuellaEsperada = Huella(await servicio.Revertir(empresa.Id, usuario.Id, p, false, default)); await servicio.Revertir(empresa.Id, usuario.Id, p, true, default); }
    var rv = new ReversionAnticipoRequest { SolicitudId = Guid.NewGuid(), AplicacionId = x1.Id, Fecha = hoy, Motivo = "Corrección" }; await Revertir(rv);
    await servicio.Revertir(empresa.Id, usuario.Id, rv, true, default);
    Pass(await db.ReversionesAnticipoProveedor.CountAsync() == 1, "Reintento idempotente reversión");
    Pass((await SaldosCompra.Consultar(db, empresa.Id).SingleAsync(f => f.Id == f1.Id)).Pendiente == 70, "Reversión restaura deuda");
    Pass((await SaldosCompra.Consultar(db, empresa.Id, hoy.AddDays(-1)).SingleAsync(f => f.Id == f1.Id)).Pendiente == 0, "Consulta histórica antes de reversión");
    await Revertir(new() { SolicitudId = Guid.NewGuid(), AplicacionId = x3.Id, Fecha = hoy, Motivo = "Corrección" });
    await Revertir(revertir);
    Pass(await db.AnticiposProveedor.CountAsync() == 2 && await db.AplicacionesAnticipoProveedor.CountAsync() == 3, "Reversiones preservan historial");
    await Rechazo(() => servicio.Aplicar(empresa.Id, usuario.Id, Aplicacion(a1, f1, 1), false, default), "Anticipo revertido no reutilizable");
    var fUsd = await Factura("USD1", 100, "USD", 750); var usd = await Registrar(Datos("USDANT", 100, "USD", 7.6m));
    await Rechazo(() => servicio.Aplicar(empresa.Id, usuario.Id, Aplicacion(usd, f1, 1), false, default), "Cruce de monedas rechazado");
    var usd1 = await Aplicar(Aplicacion(usd, fUsd, 33.33m)); var usd2 = await Aplicar(Aplicacion(usd, fUsd, 66.67m));
    Pass(usd1.AnticipoConsumidoGtq + usd2.AnticipoConsumidoGtq == 760 && usd1.DeudaCanceladaGtq + usd2.DeudaCanceladaGtq == 750 && usd1.DiferenciaGtq + usd2.DiferenciaGtq == 10, "USD preserva bases y absorbe centavos finales");
    var usdSaldo = await SaldosCompra.Consultar(db, empresa.Id).SingleAsync(f => f.Id == fUsd.Id);
    Pass(usdSaldo.Pendiente == 0 && usdSaldo.PendienteGtq == 0, "Factura USD totalmente liquidada");
    foreach (var asientoId in await db.AplicacionesAnticipoProveedor.Select(a => a.AsientoId).ToListAsync()) {
        var ls = await db.DetallesAsiento.Where(l => l.AsientoContableId == asientoId).ToListAsync(); Pass(ls.Sum(l => l.Debe) == ls.Sum(l => l.Haber), "Asiento de aplicación cuadrado");
    }
    Pass(JsonSerializer.SerializeToElement(await servicio.Historial(empresa.Id, 1, default)).GetProperty("items").GetArrayLength() == 3, "Historial y consultas EF traducibles");
    var historialAnticipos = JsonSerializer.SerializeToElement(await servicio.Historial(empresa.Id, 1, default));
    Pass(historialAnticipos.GetProperty("items").EnumerateArray().Single(a => a.GetProperty("Id").GetGuid() == a1.Id).GetProperty("disponible").GetDecimal() == 0, "Anticipo revertido muestra disponibilidad cero");
    await servicio.Opciones(empresa.Id, default); Pass(true, "Opciones integradas");
    var reporte = JsonSerializer.SerializeToElement(await new EstadoProveedorService(db).Consultar(empresa.Id, proveedor.Id, fecha, hoy, "GTQ", default));
    Pass(reporte.GetProperty("anticiposDisponibles").GetString() == "50.00" && reporte.GetProperty("saldoFinal").GetString() == "150.00", "Estado distingue activo disponible y deuda");
    var historico = JsonSerializer.SerializeToElement(await new EstadoProveedorService(db).Consultar(empresa.Id, proveedor.Id, fecha, hoy.AddDays(-1), "GTQ", default));
    Pass(historico.GetProperty("saldoFinal").GetString() == "0.00" && historico.GetProperty("anticiposDisponibles").GetString() == "50.00", "Estado de corte ignora reversiones posteriores");
    await new PagosProveedorService(db).Opciones(empresa.Id, default); Pass(true, "Opciones de pagos usan saldo integrado");
    var pago = new PagoProveedorRequest { SolicitudId = Guid.NewGuid(), FacturaId = f1.Id, Fecha = hoy, CuentaSalidaId = banco.Id, Referencia = "PAGO", Importe = 71, TipoCambio = 1 };
    await Rechazo(() => new PagosProveedorService(db).Procesar(empresa.Id, usuario.Id, pago, false, default), "Pago no puede ignorar anticipos");
    var concurrente = Aplicacion(a2, f1, 40); concurrente.Fecha = hoy;
    concurrente.HuellaEsperada = Huella(await servicio.Aplicar(empresa.Id, usuario.Id, concurrente, false, default));
    async Task ConfirmacionConcurrente() { await using var otroDb = new ApplicationDbContext(options); await new AnticiposProveedorService(otroDb).Aplicar(empresa.Id, usuario.Id, concurrente, true, default); }
    await Task.WhenAll(ConfirmacionConcurrente(), ConfirmacionConcurrente());
    Pass(await db.AplicacionesAnticipoProveedor.CountAsync(a => a.SolicitudId == concurrente.SolicitudId) == 1, "Confirmaciones concurrentes idempotentes");
    var numeroAsientos = await db.AsientosContables.CountAsync(); var numeroAnticipos = await db.AnticiposProveedor.CountAsync();
    var falla = Datos("FALLO"); falla.HuellaEsperada = Huella(await servicio.Registrar(empresa.Id, usuario.Id, falla, false, default));
    await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER PruebaFalloAnticipo ON AnticiposProveedor AFTER INSERT AS BEGIN THROW 51099, 'Fallo anticipo simulado', 1; END");
    try { await servicio.Registrar(empresa.Id, usuario.Id, falla, true, default); throw new Exception("Fallo simulado no fue detectado"); }
    catch (DbUpdateException) { Pass(true, "Fallo de persistencia rechazado"); }
    await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PruebaFalloAnticipo"); db.ChangeTracker.Clear();
    Pass(await db.AsientosContables.CountAsync() == numeroAsientos && await db.AnticiposProveedor.CountAsync() == numeroAnticipos, "Rollback no deja documento ni asiento parcial");
    var contabilidad = new SistemaContable.Api.Services.Inventario.ContabilizacionInventarioService(db);
    var valoracion = new SistemaContable.Api.Services.Inventario.ValoracionInventarioService(db, contabilidad);
    var facturasService = new FacturasCompraService(db, new SistemaContable.Api.Services.Inventario.MovimientosInventarioService(db, valoracion));
    var listaFacturas = JsonSerializer.SerializeToElement(await facturasService.Historial(empresa.Id, 1, default));
    Pass(listaFacturas.GetProperty("items").EnumerateArray().Single(f => f.GetProperty("Id").GetGuid() == f1.Id).GetProperty("saldoPendiente").GetDecimal() == 30, "Listado de facturas usa deuda tras anticipos");
    var origen = await Factura("CREDITO", 100);
    var asientoPago = new AsientoContable { EmpresaId = empresa.Id, Numero = (await db.AsientosContables.MaxAsync(a => a.Numero)) + 1, PeriodoContableId = periodo.Id, Fecha = hoy, Concepto = "Pago anterior", Moneda = "GTQ", TipoCambio = 1 };
    var asientoNota = new AsientoContable { EmpresaId = empresa.Id, Numero = asientoPago.Numero + 1, PeriodoContableId = periodo.Id, Fecha = hoy, Concepto = "Crédito anterior", Moneda = "GTQ", TipoCambio = 1 };
    var nota = new NotaCreditoCompra { EmpresaId = empresa.Id, ProveedorId = proveedor.Id, FacturaId = origen.Id, SolicitudId = Guid.NewGuid(), AsientoId = asientoNota.Id, Fecha = hoy, FechaDocumento = hoy, Serie = "NC", Numero = "1", Total = 30, TotalGtq = 30 };
    db.AddRange(asientoPago, asientoNota, nota, new PagoProveedor { EmpresaId = empresa.Id, FacturaId = origen.Id, SolicitudId = Guid.NewGuid(), AsientoId = asientoPago.Id, CuentaSalidaId = banco.Id, Fecha = hoy, Referencia = "ANTERIOR", Moneda = "GTQ", Importe = 100, DeudaCanceladaGtq = 100, SalidaGtq = 100, TipoCambio = 1 });
    await db.SaveChangesAsync();
    var saldosService = new AplicacionesSaldoProveedorService(db);
    var opcionesSaldo = JsonSerializer.SerializeToElement(await saldosService.Opciones(empresa.Id, proveedor.Id, "GTQ", default));
    Pass(opcionesSaldo.GetProperty("creditos").GetArrayLength() == 1, "Créditos disponibles conservan consulta integrada");
    var traslado = new AplicacionSaldoProveedorRequest { SolicitudId = Guid.NewGuid(), NotaCreditoId = nota.Id, FacturaDestinoId = f1.Id, Fecha = hoy, Importe = 31 };
    await Rechazo(() => saldosService.Procesar(empresa.Id, usuario.Id, traslado, false, default), "Traslado no supera deuda tras anticipos");
    traslado.Importe = 10; traslado.HuellaEsperada = Huella(await saldosService.Procesar(empresa.Id, usuario.Id, traslado, false, default)); await saldosService.Procesar(empresa.Id, usuario.Id, traslado, true, default);
    Pass((await SaldosCompra.Consultar(db, empresa.Id).SingleAsync(f => f.Id == f1.Id)).Pendiente == 20, "Saldos a favor y anticipos conviven en una factura");
    // Permisos distintos incluso para las vistas previas.
    var miembro = new UsuarioEmpresa { EmpresaId = empresa.Id, UsuarioId = usuario.Id, Activo = true };
    var rol = new Rol { EmpresaId = empresa.Id, Nombre = "Consulta", Activo = true };
    var permiso = new Permiso { Codigo = CatalogoPermisos.AnticiposProveedorVer, Nombre = "Consulta", Modulo = "Compras", Activo = true };
    db.AddRange(miembro, rol, permiso); db.UsuarioEmpresaRoles.Add(new() { UsuarioEmpresaId = miembro.Id, RolId = rol.Id }); db.RolPermisos.Add(new() { RolId = rol.Id, PermisoId = permiso.Id }); await db.SaveChangesAsync();
    async Task<bool> Permitido(string metodo, string accion) {
        var http = new DefaultHttpContext(); http.Request.Method = metodo; http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()), new Claim("empresaId", empresa.Id.ToString()) }, "tests"));
        var ruta = new RouteData(); ruta.Values["controller"] = "AnticiposProveedor"; ruta.Values["action"] = accion; ruta.Values["empresaId"] = empresa.Id.ToString();
        var ctx = new AuthorizationFilterContext(new ActionContext(http, ruta, new ActionDescriptor()), new List<IFilterMetadata>()); await new AccesoAplicacionFilter(db).OnAuthorizationAsync(ctx); return ctx.Result == null;
    }
    Pass(await Permitido("GET", "Opciones"), "Permiso ver permite consulta");
    foreach (var accion in new[] { "VistaPrevia", "Registrar", "VistaPreviaAplicacion", "Aplicar", "VistaPreviaReversion", "Revertir" }) Pass(!await Permitido("POST", accion), "Consulta no autoriza " + accion);
    Pass(await db.PagosProveedor.CountAsync() == 1, "Anticipos no agregan pagos al historial anterior");
    Console.WriteLine($"TOTAL: {passed} pruebas correctas.");
}
finally
{
    // Nombre generado arriba, no modificable por argumentos ni configuración de producción.
    if (!nombre.StartsWith("SistemaContable_AnticiposTests_") || nombre.Length != "SistemaContable_AnticiposTests_".Length + 32) throw new InvalidOperationException("Base de pruebas inválida.");
    if (creada) await db.Database.EnsureDeletedAsync();
}
