namespace SistemaContable.Api.Services.Seguridad;

public static class CatalogoPermisos
{
    public const string NotasCreditoVer = "compras.notas.ver";
    public const string NotasCreditoCrear = "compras.notas.crear";
    public const string EstadoProveedorVer = "compras.estado.ver";
    public const string PagosProveedorRevertir = "compras.pagos.revertir";
    public const string PagosProveedorVer = "compras.pagos.ver";
    public const string PagosProveedorCrear = "compras.pagos.crear";
    public const string FacturasCompraVer = "compras.facturas.ver";
    public const string FacturasCompraCrear = "compras.facturas.crear";
    public const string ProveedoresVer = "compras.proveedores.ver";
    public const string ProveedoresCrear = "compras.proveedores.crear";
    public const string ProveedoresEditar = "compras.proveedores.editar";
    public const string InventarioContabilidadVer = "inventario.contabilidad.ver";
    public const string InventarioContabilidadAdministrar = "inventario.contabilidad.administrar";
    public const string InventarioCostosCorregir = "inventario.costos.corregir";
    public const string InventarioValoracionVer = "inventario.valoracion.ver";
    public const string InventarioValoracionCrear = "inventario.valoracion.crear";
    // CONTABILIDAD - PLAN DE CUENTAS
    public const string CuentasVer =
        "contabilidad.cuentas.ver";

    public const string CuentasCrear =
        "contabilidad.cuentas.crear";

    public const string CuentasEditar =
        "contabilidad.cuentas.editar";

    public const string CuentasEliminar =
        "contabilidad.cuentas.eliminar";


    // CONTABILIDAD - PERIODOS
    public const string PeriodosVer =
        "contabilidad.periodos.ver";

    public const string PeriodosAdministrar =
        "contabilidad.periodos.administrar";


    // CONTABILIDAD - ASIENTOS
    public const string AsientosVer =
        "contabilidad.asientos.ver";

    public const string AsientosCrear =
        "contabilidad.asientos.crear";

    public const string AsientosEditar =
        "contabilidad.asientos.editar";

    public const string AsientosAnular =
        "contabilidad.asientos.anular";


    public const string InventarioMovimientosVer = "inventario.movimientos.ver";
    public const string InventarioMovimientosCrear = "inventario.movimientos.crear";
    // INVENTARIO - AJUSTES
    public const string InventarioAjustesVer = "inventario.ajustes.ver";
    public const string InventarioAjustesCrear ="inventario.ajustes.crear";

    // INVENTARIO
    public const string InventarioCatalogoVer =
        "inventario.catalogo.ver";

    public const string InventarioCatalogoCrear =
        "inventario.catalogo.crear";

    public const string InventarioCatalogoEditar =
        "inventario.catalogo.editar";

    public const string InventarioCatalogoEliminar =
        "inventario.catalogo.eliminar";


    // SEGURIDAD - USUARIOS
    public const string UsuariosVer =
        "seguridad.usuarios.ver";

    public const string UsuariosCrear =
        "seguridad.usuarios.crear";

    public const string UsuariosEditar =
        "seguridad.usuarios.editar";

    public const string UsuariosAsignarEmpresas =
        "seguridad.usuarios.asignar-empresas";


    // SEGURIDAD - ROLES
    public const string RolesVer =
        "seguridad.roles.ver";

    public const string RolesCrear =
        "seguridad.roles.crear";

    public const string RolesEditar =
        "seguridad.roles.editar";

    public const string RolesAsignarPermisos =
        "seguridad.roles.asignar-permisos";

    public static IReadOnlyCollection<DefinicionPermiso> Todos { get; } =
[
    new(NotasCreditoVer, "Ver notas de crédito de proveedores", "Compras", "Consultar devoluciones vinculadas a facturas."),
    new(NotasCreditoCrear, "Registrar notas de crédito de proveedores", "Compras", "Registrar devoluciones y sus créditos con auditoría."),
    new(EstadoProveedorVer, "Ver estado de cuenta por proveedor", "Compras", "Consultar movimientos y saldos por moneda a una fecha de corte."),
    new(PagosProveedorRevertir, "Revertir pagos a proveedores", "Compras", "Revisar y registrar reversiones auditadas de pagos."),
    new(PagosProveedorVer, "Ver pagos a proveedores", "Compras", "Consultar abonos e historial de pagos."),
    new(PagosProveedorCrear, "Registrar pagos a proveedores", "Compras", "Revisar y contabilizar abonos y cancelaciones."),
    new(FacturasCompraVer, "Ver facturas de compra", "Compras", "Consultar facturas y recepciones pendientes."),
    new(FacturasCompraCrear, "Registrar facturas de compra", "Compras", "Revisar y contabilizar facturas de compra."),
    new(ProveedoresVer, "Ver proveedores", "Compras", "Consultar proveedores de la empresa."),
    new(ProveedoresCrear, "Crear proveedores", "Compras", "Registrar proveedores de la empresa."),
    new(ProveedoresEditar, "Editar proveedores", "Compras", "Modificar o desactivar proveedores de la empresa."),
    // CONTABILIDAD - PLAN DE CUENTAS
    new(
        CuentasVer,
        "Ver plan de cuentas",
        "Contabilidad",
        "Permite consultar el plan de cuentas."),

    new(
        CuentasCrear,
        "Crear cuentas contables",
        "Contabilidad",
        "Permite crear cuentas en el plan de cuentas."),

    new(
        CuentasEditar,
        "Editar cuentas contables",
        "Contabilidad",
        "Permite modificar cuentas del plan de cuentas."),

    new(
        CuentasEliminar,
        "Eliminar cuentas contables",
        "Contabilidad",
        "Permite eliminar o desactivar cuentas del plan de cuentas."),


    // CONTABILIDAD - PERIODOS
    new(
        PeriodosVer,
        "Ver períodos contables",
        "Contabilidad",
        "Permite consultar los períodos contables."),

    new(
        PeriodosAdministrar,
        "Administrar períodos contables",
        "Contabilidad",
        "Permite crear, modificar, cerrar y reabrir períodos contables."),


    // CONTABILIDAD - ASIENTOS
    new(
        AsientosVer,
        "Ver asientos contables",
        "Contabilidad",
        "Permite consultar los asientos contables."),

    new(
        AsientosCrear,
        "Crear asientos contables",
        "Contabilidad",
        "Permite registrar nuevos asientos contables."),

    new(
        AsientosEditar,
        "Editar asientos contables",
        "Contabilidad",
        "Permite modificar asientos contables cuando las reglas del sistema lo permitan."),

    new(
        AsientosAnular,
        "Anular asientos contables",
        "Contabilidad",
        "Permite anular asientos contables."),


    new(InventarioMovimientosVer, "Ver existencias y movimientos", "Inventario", "Permite consultar existencias e historial por bodega."),
    new(InventarioMovimientosCrear, "Registrar movimientos", "Inventario", "Permite registrar entradas, salidas y traslados."),
    new(InventarioContabilidadVer, "Ver integración contable de inventario", "Inventario", "Permite consultar cuentas, conciliación y documentos contabilizados."),
    new(InventarioContabilidadAdministrar, "Activar integración contable de inventario", "Inventario", "Permite registrar la apertura y activar asientos automáticos."),
    new(InventarioCostosCorregir, "Corregir costos de inventario", "Inventario", "Permite corregir de forma auditada costos de entradas sin movimientos posteriores."),
    new(InventarioValoracionVer, "Ver valoración de inventario", "Inventario", "Permite consultar costos y valoración en GTQ."),
    new(InventarioValoracionCrear, "Abrir valoración de inventario", "Inventario", "Permite registrar la apertura auditada de costos."),
    new(InventarioAjustesVer, "Ver ajustes de inventario", "Inventario", "Permite consultar el historial de ajustes de inventario."),
    new(InventarioAjustesCrear, "Realizar ajustes de inventario", "Inventario", "Permite realizar ajustes y correcciones autorizadas de existencias de inventario."),

    // INVENTARIO
    new(
        InventarioCatalogoVer,
        "Ver catálogo de inventario",
        "Inventario",
        "Permite consultar el catálogo de inventario."),

    new(
        InventarioCatalogoCrear,
        "Crear elementos de inventario",
        "Inventario",
        "Permite crear elementos en el catálogo de inventario."),

    new(
        InventarioCatalogoEditar,
        "Editar elementos de inventario",
        "Inventario",
        "Permite modificar elementos del catálogo de inventario."),

    new(
        InventarioCatalogoEliminar,
        "Eliminar elementos de inventario",
        "Inventario",
        "Permite eliminar o desactivar elementos del catálogo de inventario."),


    // SEGURIDAD - USUARIOS
    new(
        UsuariosVer,
        "Ver usuarios",
        "Seguridad",
        "Permite consultar los usuarios."),

    new(
        UsuariosCrear,
        "Crear usuarios",
        "Seguridad",
        "Permite crear nuevos usuarios."),

    new(
        UsuariosEditar,
        "Editar usuarios",
        "Seguridad",
        "Permite modificar usuarios existentes."),

    new(
        UsuariosAsignarEmpresas,
        "Asignar empresas a usuarios",
        "Seguridad",
        "Permite asignar o retirar empresas a los usuarios."),


    // SEGURIDAD - ROLES
    new(
        RolesVer,
        "Ver roles",
        "Seguridad",
        "Permite consultar los roles de una empresa."),

    new(
        RolesCrear,
        "Crear roles",
        "Seguridad",
        "Permite crear roles para una empresa."),

    new(
        RolesEditar,
        "Editar roles",
        "Seguridad",
        "Permite modificar roles existentes."),

    new(
        RolesAsignarPermisos,
        "Asignar permisos a roles",
        "Seguridad",
        "Permite administrar los permisos asignados a cada rol.")
];
}
