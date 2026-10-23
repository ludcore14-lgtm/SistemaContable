using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Contabilidad;

// Herramienta explícita, no un seeder de arranque. Sin --aplicar revierte toda la operación.
string Parametro(string nombre) {
    var i = Array.IndexOf(args, nombre);
    if (i < 0 || i + 1 >= args.Length) throw new ArgumentException($"Falta {nombre}.");
    return args[i + 1];
}
var empresa = Guid.Parse(Parametro("--empresa"));
var anio = int.Parse(Parametro("--anio")); var mes = int.Parse(Parametro("--mes"));
var aplicar = args.Contains("--aplicar");
var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection") ?? throw new InvalidOperationException("Configura la conexión fuera del repositorio.");
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
var recurso = "preparar-catalogo-" + empresa;
await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Configuración ocupada', 1;");
var compania = await db.Empresas.SingleAsync(x => x.Id == empresa && x.Activa);
var cuentas = await db.CuentasContables.Where(x => x.EmpresaId == empresa).ToDictionaryAsync(x => x.Codigo);
var servicio = new CuentaContableService(db);
var nuevas = new (string Codigo, string Nombre, TipoCuenta Tipo, string Padre)[] {
    ("1.1.1.2", "CAJA USD", TipoCuenta.Activo, "1.1.1"),
    ("1.1.2", "BANCOS", TipoCuenta.Activo, "1.1"),
    ("1.1.2.1", "BANCOS GTQ", TipoCuenta.Activo, "1.1.2"),
    ("1.1.2.2", "BANCOS USD", TipoCuenta.Activo, "1.1.2"),
    ("1.1.3", "CUENTAS POR COBRAR", TipoCuenta.Activo, "1.1"),
    ("1.1.3.1", "CLIENTES GTQ", TipoCuenta.Activo, "1.1.3"),
    ("1.1.3.2", "CLIENTES USD", TipoCuenta.Activo, "1.1.3"),
    ("1.1.4", "INVENTARIOS", TipoCuenta.Activo, "1.1"),
    ("1.1.4.1", "INVENTARIO DE MERCADERIAS", TipoCuenta.Activo, "1.1.4"),
    ("1.1.5", "IMPUESTOS POR RECUPERAR", TipoCuenta.Activo, "1.1"),
    ("1.1.5.1", "IVA CREDITO FISCAL", TipoCuenta.Activo, "1.1.5"),
    ("1.1.6", "ANTICIPOS A PROVEEDORES", TipoCuenta.Activo, "1.1"),
    ("1.1.6.1", "ANTICIPOS A PROVEEDORES GTQ", TipoCuenta.Activo, "1.1.6"),
    ("1.1.6.2", "ANTICIPOS A PROVEEDORES USD", TipoCuenta.Activo, "1.1.6"),
    ("2.2", "PROVEEDORES USD", TipoCuenta.Pasivo, "2"),
    ("2.3", "RECEPCIONES PENDIENTES DE FACTURA", TipoCuenta.Pasivo, "2"),
    ("2.3.1", "RECEPCIONES PENDIENTES GTQ", TipoCuenta.Pasivo, "2.3"),
    ("2.3.2", "RECEPCIONES PENDIENTES USD", TipoCuenta.Pasivo, "2.3"),
    ("3.1", "SALDOS DE APERTURA POR CONCILIAR", TipoCuenta.Patrimonio, "3"),
    ("4.1", "VENTAS DE MERCADERIAS", TipoCuenta.Ingreso, "4"),
    ("4.2", "AJUSTES POSITIVOS DE INVENTARIO", TipoCuenta.Ingreso, "4"),
    ("4.3", "GANANCIA POR DIFERENCIAL CAMBIARIO", TipoCuenta.Ingreso, "4"),
    ("5.1", "COSTO DE VENTAS DE MERCADERIAS", TipoCuenta.Costo, "5"),
    ("6.1", "AJUSTES NEGATIVOS DE INVENTARIO", TipoCuenta.Gasto, "6"),
    ("6.2", "PERDIDA POR DIFERENCIAL CAMBIARIO", TipoCuenta.Gasto, "6"),
    ("6.3", "DIFERENCIAS DE REDONDEO", TipoCuenta.Gasto, "6")
};
int creadas = 0;
Console.WriteLine($"Empresa: {compania.Nombre}. Fecha Guatemala: {DateTime.UtcNow.AddHours(-6):yyyy-MM-dd}. Modo: {(aplicar ? "aplicar" : "simulación con reversión")}.");
foreach (var n in nuevas) {
    if (!cuentas.TryGetValue(n.Padre, out var padre) || !padre.Activa || padre.Tipo != n.Tipo)
        throw new InvalidOperationException($"Revisa la cuenta padre {n.Padre} antes de continuar.");
    // Una cuenta utilizada debe seguir siendo de movimiento, no convertirse en agrupadora.
    if (await db.DetallesAsiento.AnyAsync(x => x.CuentaContableId == padre.Id))
        throw new InvalidOperationException($"La cuenta padre {n.Padre} tiene asientos; no puede convertirse en agrupadora.");
    if (cuentas.TryGetValue(n.Codigo, out var existente)) {
        if (!existente.Activa || existente.Nombre != n.Nombre || existente.Tipo != n.Tipo || existente.CuentaPadreId != padre.Id)
            throw new InvalidOperationException($"El código {n.Codigo} existe con otra configuración. No se sobrescribirá.");
        Console.WriteLine($"EXISTE {n.Codigo} {n.Nombre}"); continue;
    }
    var creada = await servicio.CrearAsync(new CuentaContableCrearDto { EmpresaId = empresa, Codigo = n.Codigo, Nombre = n.Nombre, Tipo = n.Tipo, CuentaPadreId = padre.Id });
    cuentas[n.Codigo] = await db.CuentasContables.SingleAsync(x => x.Id == creada.Id);
    creadas++; Console.WriteLine($"NUEVA {n.Codigo} {n.Nombre}");
}
var periodo = await db.PeriodosContables.SingleOrDefaultAsync(x => x.EmpresaId == empresa && x.Anio == anio && x.Mes == mes);
if (periodo == null) {
    await new PeriodoContableService(db).CrearAsync(empresa, new PeriodoContableCrearDto { Anio = anio, Mes = mes });
    Console.WriteLine($"NUEVO período abierto {mes:D2}/{anio}.");
} else {
    if (periodo.Cerrado || periodo.FechaInicio != new DateOnly(anio,mes,1) || periodo.FechaFin != new DateOnly(anio,mes,DateTime.DaysInMonth(anio,mes)))
        throw new InvalidOperationException("El período existente está cerrado o tiene fechas distintas. No se modificará.");
    Console.WriteLine($"EXISTE período abierto {mes:D2}/{anio}.");
}
if (aplicar) await tx.CommitAsync(); else await tx.RollbackAsync();
Console.WriteLine($"FINAL: {creadas} cuentas nuevas; {(aplicar ? "guardado" : "sin cambios persistidos")}. No se registraron asientos ni saldos.");
