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
        if (controller is "Auth" or "System" or "TiendaPublica" or "TiendaConector") return;
        var principal = context.HttpContext.User;
        if (principal.Identity?.IsAuthenticated != true) { context.Result = new UnauthorizedResult(); return; }
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out var userId)) { context.Result = new UnauthorizedResult(); return; }
        var ct = context.HttpContext.RequestAborted;
        var user = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Activo, ct);
        if (user == null || (user.Bloqueado && (user.BloqueadoHastaUtc == null || user.BloqueadoHastaUtc > DateTimeOffset.UtcNow))) { context.Result = new UnauthorizedResult(); return; }
        if (user.EmpresaId.HasValue && (!Guid.TryParse(principal.FindFirstValue("empresaId"), out var empresaCuenta) || empresaCuenta != user.EmpresaId)) { context.Result = new ForbidResult(); return; }
        var empresaRuta = context.RouteData.Values[controller == "Empresas" ? "id" : "empresaId"]?.ToString();
        if (empresaRuta != null && (!Guid.TryParse(empresaRuta, out var empresaSolicitada) ||
            !Guid.TryParse(principal.FindFirstValue("empresaId"), out var empresaSesion) || empresaSolicitada != empresaSesion))
        { context.Result = new ForbidResult(); return; }
        if (controller == "SoporteOperador") { if (!user.EsPropietario) context.Result = new ForbidResult(); return; }
        if (user.TipoAcceso != SistemaContable.Api.Models.Entities.TipoAccesoUsuario.Operador) {
            var asignados = await (from m in db.UsuarioEmpresas join ur in db.UsuarioEmpresaRoles on m.Id equals ur.UsuarioEmpresaId join r in db.Roles on ur.RolId equals r.Id join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where m.UsuarioId == userId && m.EmpresaId == user.EmpresaId && m.Activo && r.EmpresaId == m.EmpresaId && r.Activo && p.Activo select p.Codigo).ToListAsync(ct);
            if (user.EsSuperUsuario || user.TipoAcceso == SistemaContable.Api.Models.Entities.TipoAccesoUsuario.Estudiante || asignados.Any(p => !AccesoAutoservicio.Permite(user.TipoAcceso, p))) {
                context.Result = new ForbidResult(); return;
            }
        }
        if (user.EsSuperUsuario) return;
        if (controller is "UsuariosAdmin" or "RolesAdmin" or "PermisosAdmin") { context.Result = new ForbidResult(); return; }
        var method = context.HttpContext.Request.Method;
        if (controller == "Empresas" && method == "GET" && !context.RouteData.Values.ContainsKey("id")) return; // List is filtered in the controller.
        var rawEmpresa = context.RouteData.Values[controller == "Empresas" ? "id" : "empresaId"]?.ToString();
        if (!Guid.TryParse(rawEmpresa, out var empresaId)) { context.Result = new ForbidResult(); return; }
        var member = await db.UsuarioEmpresas.AsNoTracking().SingleOrDefaultAsync(x => x.UsuarioId == userId && x.EmpresaId == empresaId && x.Activo, ct);
        if (member == null || !await db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activa, ct)) { context.Result = new ForbidResult(); return; }
        if (controller == "Empresas") { if (method != "GET") context.Result = new ForbidResult(); return; }
        if(controller == "Licencias") return;
        if(controller is "Rh" or "Reportes" or "Inicio" or "Correo" or "FotoUsuario" or "AvisosInternos" or "Chat" or "ChatSoporte") return;
        if(controller=="ImagenEmpresa"){if(method!="GET")context.Result=new ForbidResult();return;}
        var action = context.RouteData.Values["action"]?.ToString();
        string? permission = controller switch
        {
            "Educacion" => method == "GET" ? "educacion.ver" : action is "CrearEstudiante" or "EditarEstudiante" or "RevisarEstudiantes" or "ImportarEstudiantes" ? "educacion.estudiantes" : action is "CrearCarrera" or "EditarCarrera" or "RevisarImportacionCarreras" or "ImportarCarreras" or "CrearPeriodo" or "EditarPeriodo" ? "educacion.carreras" : action == "CrearCargo" ? "educacion.cargos" : action == "RegistrarPago" ? "educacion.cobrar" : action is "AnularPago" or "AnularCargo" ? "educacion.anular" : null,
            "Agenda" => method=="GET"?CatalogoPermisos.AgendaVer:CatalogoPermisos.AgendaEditar,
            "FirmaMedica" => CatalogoPermisos.ConsultasMedicos,
            "FichaMedica" => method=="GET"?CatalogoPermisos.ConsultasVer:CatalogoPermisos.ConsultasEditar,
            "Consultas" => method=="GET"?CatalogoPermisos.ConsultasVer:CatalogoPermisos.ConsultasEditar,
            "Conciliaciones" => method == "GET" ? action=="Bancos" ? CatalogoPermisos.BancosVer : CatalogoPermisos.ConciliacionesVer : method == "POST" ? action switch {
                "RevisarBanco" or "RegistrarBanco" => CatalogoPermisos.BancosAdministrar,
                "RevisarGuardar" or "Guardar" or "RevisarDescartar" or "Descartar" => CatalogoPermisos.ConciliacionesEditar,
                "RevisarCerrar" or "Cerrar" => CatalogoPermisos.ConciliacionesCerrar,
                "RevisarReabrir" or "Reabrir" => CatalogoPermisos.ConciliacionesReabrir,
                _ => null } : null,
            "AnticiposProveedor" => method == "GET" ? CatalogoPermisos.AnticiposProveedorVer : method == "POST" ? action switch {
                "VistaPreviaReversion" or "Revertir" => CatalogoPermisos.AnticiposProveedorRevertir,
                "VistaPreviaAplicacion" or "Aplicar" => CatalogoPermisos.AnticiposProveedorAplicar,
                "VistaPrevia" or "Registrar" => CatalogoPermisos.AnticiposProveedorCrear,
                _ => null } : null,
            "AplicacionesSaldoProveedor" => method switch{ "GET" => CatalogoPermisos.SaldosProveedorVer, "POST" => CatalogoPermisos.SaldosProveedorAplicar, _ => null},
            "NotasCredito" => method switch { "GET" => CatalogoPermisos.NotasCreditoVer, "POST" => CatalogoPermisos.NotasCreditoCrear, _ => null },
            "EstadoProveedor" => method == "GET" ? CatalogoPermisos.EstadoProveedorVer : null,
            "ReversionesPago" => method == "POST" ? CatalogoPermisos.PagosProveedorRevertir : null,
            "PagosProveedor" => method switch { "GET" => CatalogoPermisos.PagosProveedorVer, "POST" => CatalogoPermisos.PagosProveedorCrear, _ => null },
            "FacturasCompra" => method switch { "GET" => CatalogoPermisos.FacturasCompraVer, "POST" => action=="Anular"?CatalogoPermisos.NotasCreditoCrear:CatalogoPermisos.FacturasCompraCrear, _ => null },
            "Produccion" => method=="GET"?CatalogoPermisos.ProduccionVer:action is "CrearReceta" or "EditarReceta"?CatalogoPermisos.ProduccionRecetas:action=="CrearOrden"?CatalogoPermisos.ProduccionCrear:action=="Confirmar"?CatalogoPermisos.ProduccionConfirmar:action=="Anular"?CatalogoPermisos.ProduccionAnular:null,
            "CostosIniciales" => method=="GET"?CatalogoPermisos.InventarioValoracionVer:method=="POST"?CatalogoPermisos.InventarioValoracionCrear:null,
            "ContabilidadActivos" => method=="GET"?CatalogoPermisos.ActivosVer:context.RouteData.Values["tipo"]?.ToString() switch {"capitalizar"=>CatalogoPermisos.ActivosCapitalizar,"depreciar"=>CatalogoPermisos.ActivosDepreciar,"baja"=>CatalogoPermisos.ActivosBajaContable,_=>null},
            "ActivosFijos" => method=="GET"?CatalogoPermisos.ActivosVer:action is "CrearEmpleado" or "EditarEmpleado"?CatalogoPermisos.ActivosEmpleados:action is "Asignar" or "Devolver"?CatalogoPermisos.ActivosAsignar:action is "Registrar" or "Baja"?CatalogoPermisos.ActivosRegistrar:null,
            "TiposArticulo" => method=="GET"?CatalogoPermisos.InventarioCatalogoVer:CatalogoPermisos.TiposArticuloConfigurar,
            "ImportacionInventario" => method=="POST" ? CatalogoPermisos.InventarioCatalogoCrear : null,
            "LiquidacionesTarjeta" => method=="GET"?CatalogoPermisos.TarjetasVer: context.RouteData.Values["action"]?.ToString()=="Anular"?CatalogoPermisos.TarjetasAnular: method=="POST"?CatalogoPermisos.TarjetasLiquidar:null,
            "Fel" => method == "GET" ? CatalogoPermisos.FelVer : method == "PUT" ? CatalogoPermisos.FelConfigurar : method == "POST" ? CatalogoPermisos.FelSimular : null,
            "ConfiguracionVentas" => method is "GET" or "POST"?CatalogoPermisos.ConfiguracionVentasAdministrar:null,
            "NotasCreditoVenta" => method=="GET"?CatalogoPermisos.CobrosVentaVer:method=="POST"?CatalogoPermisos.CobrosVentaRevertir:null,
            "AnticiposCliente" => method=="GET"?CatalogoPermisos.CobrosVentaVer:action=="Devolver"?CatalogoPermisos.CobrosVentaRevertir:CatalogoPermisos.CobrosVentaCrear,
            "CobrosVenta" => method=="GET"?CatalogoPermisos.CobrosVentaVer:method=="POST"?action=="Configurar"?CatalogoPermisos.CuentasEditar:action=="AnularCobro"?CatalogoPermisos.CobrosVentaRevertir:CatalogoPermisos.CobrosVentaCrear:null,
            "FacturacionVenta" => (method=="GET" && (action=="OpcionesPos" || action=="CuentaCobro" || action=="PendientesDespachoPos") || method=="POST" && (action=="Directa" || action=="MarcarEntregado") && user.TipoAcceso==SistemaContable.Api.Models.Entities.TipoAccesoUsuario.Cajero) ? CatalogoPermisos.PuntoVentaUsar : method=="GET" ? CatalogoPermisos.OrdenesVer : method=="POST" ? action=="Anular" ? CatalogoPermisos.OrdenesAnular : CatalogoPermisos.OrdenesEditar : null,
            "EntregasVenta" => method=="GET" ? CatalogoPermisos.OrdenesVer : method=="POST" ? CatalogoPermisos.InventarioMovimientosCrear : null,
            "DocumentosVenta" => context.RouteData.Values["tipo"]?.ToString() switch {
                "Cotizacion" => method=="GET" ? CatalogoPermisos.CotizacionesVer : method=="PUT" ? CatalogoPermisos.CotizacionesEditar : method=="POST" ? action switch {
                    "Crear" or "AsignarBodega" => CatalogoPermisos.CotizacionesEditar,
                    "RevisarConfirmacion" or "Confirmar" => CatalogoPermisos.CotizacionesConfirmar,
                    "Anular" => CatalogoPermisos.CotizacionesAnular,
                    "Convertir" => CatalogoPermisos.CotizacionesConvertir, _ => null } : null,
                "Orden" => method=="GET" ? CatalogoPermisos.OrdenesVer : method=="PUT" ? CatalogoPermisos.OrdenesEditar : method=="POST" ? action switch {
                    "Crear" or "AsignarBodega" => CatalogoPermisos.OrdenesEditar,
                    "RevisarConfirmacion" or "Confirmar" => CatalogoPermisos.OrdenesConfirmar,
                    "Anular" => CatalogoPermisos.OrdenesAnular, _ => null } : null, _ => null },
            "Clientes" => method=="POST" && action=="CrearPos" ? CatalogoPermisos.PuntoVentaUsar : method switch { "GET" => CatalogoPermisos.ClientesVer, "POST" => CatalogoPermisos.ClientesCrear, "PUT" => CatalogoPermisos.ClientesEditar, _ => null },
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
            "TiendaAdmin" => method == "GET" ? CatalogoPermisos.OrdenesVer : CatalogoPermisos.OrdenesEditar,
            "TiendaConfiguracion" => method == "GET" ? CatalogoPermisos.OrdenesVer : CatalogoPermisos.OrdenesEditar,
            _ => null
        };
        var permisos = controller=="TiposArticulo"&&method=="GET"?new[]{CatalogoPermisos.InventarioCatalogoVer,CatalogoPermisos.TiposArticuloConfigurar}: controller == "TipoCambioInventario" && method == "GET"
            ? new[] { CatalogoPermisos.InventarioCatalogoCrear, CatalogoPermisos.InventarioCatalogoEditar, CatalogoPermisos.AnticiposProveedorCrear, CatalogoPermisos.PagosProveedorCrear, CatalogoPermisos.FacturasCompraCrear, CatalogoPermisos.InventarioCostosCorregir, CatalogoPermisos.InventarioValoracionVer, CatalogoPermisos.InventarioValoracionCrear, CatalogoPermisos.InventarioMovimientosCrear, CatalogoPermisos.InventarioAjustesCrear }
            : controller == "TipoCambioContable" && method == "GET" ? new[] { CatalogoPermisos.AsientosVer, CatalogoPermisos.AsientosCrear, CatalogoPermisos.AsientosEditar }
            : permission == null ? Array.Empty<string>() : new[] { permission };
        var allowed = permisos.Length > 0 && await (
            from ur in db.UsuarioEmpresaRoles join r in db.Roles on ur.RolId equals r.Id
            join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id
            where ur.UsuarioEmpresaId == member.Id && r.EmpresaId == empresaId && r.Activo && p.Activo && permisos.Contains(p.Codigo) select p.Id).AnyAsync(ct);
        if(controller=="FacturacionVenta"&&action=="PendientesDespachoPos"&&method=="GET"&&!allowed){allowed=await(from ur in db.UsuarioEmpresaRoles join r in db.Roles on ur.RolId equals r.Id join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where ur.UsuarioEmpresaId==member.Id&&r.EmpresaId==empresaId&&r.Activo&&p.Activo&&p.Codigo==CatalogoPermisos.OrdenesVer select p.Id).AnyAsync(ct);}
        if(controller=="FacturacionVenta"&&action=="MarcarEntregado"&&method=="POST"&&!allowed&&Guid.TryParse(context.RouteData.Values["id"]?.ToString(),out var facturaPosId)){
            var tienePos=await(from ur in db.UsuarioEmpresaRoles join r in db.Roles on ur.RolId equals r.Id join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where ur.UsuarioEmpresaId==member.Id&&r.EmpresaId==empresaId&&r.Activo&&p.Activo&&p.Codigo==CatalogoPermisos.PuntoVentaUsar select p.Id).AnyAsync(ct);
            allowed=tienePos&&await db.PreparacionesFacturaVenta.AnyAsync(f=>f.Id==facturaPosId&&f.EmpresaId==empresaId&&f.Modalidad=="POS",ct);
        }
        if(allowed && ((controller=="DocumentosVenta" && action=="Convertir") || (controller=="EntregasVenta" && method=="POST"))) {
            allowed=await (from ur in db.UsuarioEmpresaRoles join r in db.Roles on ur.RolId equals r.Id join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where ur.UsuarioEmpresaId==member.Id&&r.EmpresaId==empresaId&&r.Activo&&p.Activo&&p.Codigo==(controller=="EntregasVenta"?CatalogoPermisos.OrdenesVer:CatalogoPermisos.OrdenesEditar) select p.Id).AnyAsync(ct);
        }
        if(allowed&&controller=="FacturacionVenta"&&(action=="Directa"||action=="DesdeOrden")&&user.TipoAcceso!=SistemaContable.Api.Models.Entities.TipoAccesoUsuario.Cajero) {
            var permisoFisico=await(from ur in db.UsuarioEmpresaRoles join r in db.Roles on ur.RolId equals r.Id join rp in db.RolPermisos on r.Id equals rp.RolId join p in db.Permisos on rp.PermisoId equals p.Id where ur.UsuarioEmpresaId==member.Id&&r.EmpresaId==empresaId&&r.Activo&&p.Activo&&p.Codigo==CatalogoPermisos.InventarioMovimientosCrear select p.Id).AnyAsync(ct);
            if(!permisoFisico){allowed=false;var request=context.HttpContext.Request;request.EnableBuffering();try{using var reader=new StreamReader(request.Body,System.Text.Encoding.UTF8,leaveOpen:true);var texto=await reader.ReadToEndAsync(ct);var json=new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
                if(action=="Directa"){var datos=System.Text.Json.JsonSerializer.Deserialize<SistemaContable.Api.Controllers.VentaDirectaRequest>(texto,json);var ids=datos?.Lineas?.Select(l=>l.ArticuloId).Distinct().ToArray()??[];allowed=datos?.OrdenId==null&&ids.Length>0&&await db.Articulos.CountAsync(a=>a.EmpresaId==empresaId&&a.TipoProducto=="Servicio"&&ids.Contains(a.Id),ct)==ids.Length;}
                else{var datos=System.Text.Json.JsonSerializer.Deserialize<SistemaContable.Api.Controllers.FacturarOrdenRequest>(texto,json);var orden=datos==null?null:await db.DocumentosVenta.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==datos.OrdenId&&o.EmpresaId==empresaId,ct);var contenido=orden==null?null:System.Text.Json.JsonSerializer.Deserialize<SistemaContable.Api.Controllers.VentaDatos>(orden.DatosJson,json);allowed=contenido?.Lineas.Count>0&&contenido.Lineas.All(l=>l.Servicio);}
            }catch(System.Text.Json.JsonException){allowed=false;}finally{request.Body.Position=0;}}
        }
        if (!allowed) context.Result = new ForbidResult();
    }
}

