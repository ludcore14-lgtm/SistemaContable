using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SistemaContable.Api.Data;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class LicenciaAplicacionFilter(ApplicationDbContext db, IConfiguration config) : IAsyncActionFilter
{
    public static string? Modulo(string? controller) => controller switch
    {
        "Educacion" => "educacion",
        "Rh" or "RhNomina" => "rh",
        "Consultas" or "FichaMedica" or "FirmaMedica" => "consultas",
        "Produccion" => "produccion",
        "Inventario" or "AjustesInventario" or "MovimientosInventario" or "ValoracionInventario" or "CorreccionesCostoInventario" or "ImportacionInventario" or "TiposArticulo" or "CostosIniciales" or "TipoCambioInventario" => "inventarios",
        "CuentasContables" or "PeriodosContables" or "AsientosContables" or "Conciliaciones" or "ActivosFijos" or "ContabilidadActivos" or "ContabilidadInventario" or "ConfiguracionVentas" or "TipoCambioContable" => "contabilidad",
        "Clientes" or "DocumentosVenta" or "EntregasVenta" or "FacturacionVenta" or "AnticiposCliente" or "CobrosVenta" or "NotasCreditoVenta" or "LiquidacionesTarjeta" or "Fel" or "TiendaAdmin" or "TiendaConfiguracion" => "ventas",
        "Proveedores" or "FacturasCompra" or "PagosProveedor" or "ReversionesPago" or "AnticiposProveedor" or "AplicacionesSaldoProveedor" or "NotasCredito" or "EstadoProveedor" => "compras",
        _ => null
    };
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var controller = context.RouteData.Values["controller"]?.ToString();
        if (controller is "Auth" or "System" or "TiendaPublica" or "TiendaConector") { await next(); return; }
        if (!Guid.TryParse(context.HttpContext.User.FindFirstValue("empresaId"), out var empresa)) { await next(); return; }
        var actorTexto=context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)??context.HttpContext.User.FindFirstValue("sub");
        if (Guid.TryParse(actorTexto,out var actor) && await db.Usuarios.AnyAsync(u=>u.Id==actor&&u.Activo&&u.EsPropietario,context.HttpContext.RequestAborted)) {await next();return;}
        if (controller == "ChatSoporte" || controller == "Chat" && context.RouteData.Values["action"]?.ToString() is "Resumen" or "Leer") {await next();return;}
        ContratoLicencia? licencia;
        try { licencia = await new LicenciasService(db, config).Leer(empresa, context.HttpContext.RequestAborted); }
        catch (ArgumentException)
        {
            if (controller == "Licencias") { await next(); return; }
            context.Result = new ObjectResult(new { codigo = "licencia_invalida", message = "No se pudo validar la licencia. Contacta a soporte o instala una renovación válida." }) { StatusCode = 403 }; return;
        }
        if (licencia == null || controller == "Licencias") { await next(); return; }
        var modulo = Modulo(controller);
        if (!PoliticaLicencia.Permite(licencia, modulo))
        { context.Result = new ObjectResult(new { codigo = "modulo_no_contratado", message = "Este módulo no está incluido en la licencia de esta empresa." }) { StatusCode = 403 }; return; }
        var estado = PoliticaLicencia.Estado(licencia, PoliticaLicencia.Hoy);
        // License installation and report exports remain available. Backups can be created/downloaded, never restored after expiry.
        var action = context.RouteData.Values["action"]?.ToString();
        var lectura = HttpMethods.IsGet(context.HttpContext.Request.Method) || HttpMethods.IsHead(context.HttpContext.Request.Method) ||
            controller == "Reportes" && (action is "PdfCatalogo" or "ProbarCatalogo") ||
            controller == "Respaldos" && (action is "Crear" or "Verificar");
        if ((estado is "pendiente" or "solo_consulta") && !lectura)
        { context.Result = new ObjectResult(new { codigo = "licencia_solo_consulta", message = "La licencia requiere renovación. Puedes consultar datos y reportes; no se permiten nuevas operaciones." }) { StatusCode = 403 }; return; }
        await next();
    }
}
