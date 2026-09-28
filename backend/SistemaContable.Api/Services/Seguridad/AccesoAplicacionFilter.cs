using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
namespace SistemaContable.Api.Services.Seguridad;

// Checks current database assignments as well as JWT identity: revocation applies immediately.
public sealed class AccesoAplicacionFilter(ApplicationDbContext db) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var controller = context.RouteData.Values["controller"]?.ToString();
        if (controller is "Auth" or "System") return;
        var principal = context.HttpContext.User;
        if (principal.Identity?.IsAuthenticated != true) { context.Result = new UnauthorizedResult(); return; }
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out var userId)) { context.Result = new UnauthorizedResult(); return; }
        var ct = context.HttpContext.RequestAborted;
        var user = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Activo, ct);
        if (user == null || (user.Bloqueado && (user.BloqueadoHastaUtc == null || user.BloqueadoHastaUtc > DateTimeOffset.UtcNow))) { context.Result = new UnauthorizedResult(); return; }
        var empresaRuta = context.RouteData.Values[controller == "Empresas" ? "id" : "empresaId"]?.ToString();
        if (empresaRuta != null && (!Guid.TryParse(empresaRuta, out var empresaSolicitada) ||
            !Guid.TryParse(principal.FindFirstValue("empresaId"), out var empresaSesion) || empresaSolicitada != empresaSesion))
        { context.Result = new ForbidResult(); return; }
        if (user.EsSuperUsuario) return;
        if (controller is "UsuariosAdmin" or "RolesAdmin" or "PermisosAdmin") { context.Result = new ForbidResult(); return; }
        var method = context.HttpContext.Request.Method;
        if (controller == "Empresas" && method == "GET" && !context.RouteData.Values.ContainsKey("id")) return; // List is filtered in the controller.
        var rawEmpresa = context.RouteData.Values[controller == "Empresas" ? "id" : "empresaId"]?.ToString();
        if (!Guid.TryParse(rawEmpresa, out var empresaId)) { context.Result = new ForbidResult(); return; }
        var member = await db.UsuarioEmpresas.AsNoTracking().SingleOrDefaultAsync(x => x.UsuarioId == userId && x.EmpresaId == empresaId && x.Activo, ct);
        if (member == null || !await db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activa, ct)) { context.Result = new ForbidResult(); return; }
        if (controller == "Empresas") { if (method != "GET") context.Result = new ForbidResult(); return; }
        var action = context.RouteData.Values["action"]?.ToString();
        string? permission = controller switch
        {
            "NotasCredito" => method switch { "GET" => CatalogoPermisos.NotasCreditoVer, "POST" => CatalogoPermisos.NotasCreditoCrear, _ => null },
            "EstadoProveedor" => method == "GET" ? CatalogoPermisos.EstadoProveedorVer : null,
            "ReversionesPago" => method == "POST" ? CatalogoPermisos.PagosProveedorRevertir : null,
            "PagosProveedor" => method switch { "GET" => CatalogoPermisos.PagosProveedorVer, "POST" => CatalogoPermisos.PagosProveedorCrear, _ => null },
            "FacturasCompra" => method switch { "GET" => CatalogoPermisos.FacturasCompraVer, "POST" => CatalogoPermisos.FacturasCompraCrear, _ => null },
            "Proveedores" => method switch { "GET" => CatalogoPermisos.ProveedoresVer, "POST" => CatalogoPermisos.ProveedoresCrear, "PUT" => CatalogoPermisos.ProveedoresEditar, _ => null },
            "CuentasContables" => method switch { "GET" => CatalogoPermisos.CuentasVer, "POST" => CatalogoPermisos.CuentasCrear, "PUT" => CatalogoPermisos.CuentasEditar, "DELETE" => CatalogoPermisos.CuentasEliminar, _ => null },
            "PeriodosContables" => method == "GET" ? CatalogoPermisos.PeriodosVer : CatalogoPermisos.PeriodosAdministrar,
            "AsientosContables" => method switch { "GET" => CatalogoPermisos.AsientosVer, "POST" => CatalogoPermisos.AsientosCrear, "PUT" => CatalogoPermisos.AsientosEditar, "PATCH" when action == "Anular" => CatalogoPermisos.AsientosAnular, _ => null },
            "CorreccionesCostoInventario" => method switch { "GET" => CatalogoPermisos.InventarioValoracionVer, "POST" => CatalogoPermisos.InventarioCostosCorregir, _ => null },
            "ContabilidadInventario" => method switch { "GET" => CatalogoPermisos.InventarioContabilidadVer, "POST" => CatalogoPermisos.InventarioContabilidadAdministrar, _ => null },
            "ValoracionInventario" => method switch { "GET" => CatalogoPermisos.InventarioValoracionVer, "POST" => CatalogoPermisos.InventarioValoracionCrear, _ => null },
            "MovimientosInventario" => method switch { "GET" => CatalogoPermisos.InventarioMovimientosVer, "POST" => CatalogoPermisos.InventarioMovimientosCrear, _ => null },
            "AjustesInventario" => method switch { "GET" => CatalogoPermisos.InventarioAjustesVer, "POST" => CatalogoPermisos.InventarioAjustesCrear, _ => null},
            "Inventario" => method switch { "GET" => CatalogoPermisos.InventarioCatalogoVer, "POST" => CatalogoPermisos.InventarioCatalogoCrear, "PUT" => CatalogoPermisos.InventarioCatalogoEditar, "PATCH" when action == "Activar" => CatalogoPermisos.InventarioCatalogoEditar, "PATCH" when action == "Desactivar" => CatalogoPermisos.InventarioCatalogoEliminar, _ => null },
            _ => null
        };
        var permisos = controller == "TipoCambioInventario" && method == "GET"
            ? new[] { CatalogoPermisos.PagosProveedorCrear, CatalogoPermisos.FacturasCompraCrear, CatalogoPermisos.InventarioCostosCorregir, CatalogoPermisos.InventarioValoracionVer, CatalogoPermisos.InventarioValoracionCrear, CatalogoPermisos.InventarioMovimientosCrear, CatalogoPermisos.InventarioAjustesCrear }
            : controller == "TipoCambioContable" && method == "GET" ? new[] { CatalogoPermisos.AsientosVer, CatalogoPermisos.AsientosCrear, CatalogoPermisos.AsientosEditar }
            : permission == null ? Array.Empty<string>() : new[] { permission };
        var allowed = permisos.Length > 0 && await (
            from ur in db.UsuarioEmpresaRoles join r in db.Roles on ur.RolId equals r.Id
            join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id
            where ur.UsuarioEmpresaId == member.Id && r.EmpresaId == empresaId && r.Activo && p.Activo && permisos.Contains(p.Codigo) select p.Id).AnyAsync(ct);
        if (!allowed) context.Result = new ForbidResult();
    }
}
