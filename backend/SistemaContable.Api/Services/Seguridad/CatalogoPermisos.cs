namespace SistemaContable.Api.Services.Seguridad;

public static class CatalogoPermisos
{
    public const string AgendaVer="agenda.ver";
    public const string AgendaEditar="agenda.editar";
    public const string ConsultasMedicos="consultas.medicos";
    public const string ConsultasOptica="consultas.optica";
    public const string ConsultasVer="consultas.ver";
    public const string ConsultasEditar="consultas.editar";
    public const string ActivosCapitalizar="contabilidad.activos.capitalizar";
    public const string ActivosDepreciar="contabilidad.activos.depreciar";
    public const string ActivosBajaContable="contabilidad.activos.baja-contable";
    public const string ActivosVer="contabilidad.activos.ver";
    public const string ActivosRegistrar="contabilidad.activos.registrar";
    public const string ActivosAsignar="contabilidad.activos.asignar";
    public const string ActivosEmpleados="contabilidad.activos.empleados";
    public const string TiposArticuloConfigurar="inventario.tipos.configurar";
    public const string ProduccionVer="produccion.ver";
    public const string ProduccionRecetas="produccion.recetas.editar";
    public const string ProduccionCrear="produccion.ordenes.crear";
    public const string ProduccionConfirmar="produccion.ordenes.confirmar";
    public const string ProduccionAnular="produccion.ordenes.anular";
    public const string TarjetasVer="ventas.tarjetas.ver";
    public const string TarjetasLiquidar="ventas.tarjetas.liquidar";
    public const string TarjetasAnular="ventas.tarjetas.anular";
    public const string FelVer="fel.conexion.ver";
    public const string FelConfigurar="fel.conexion.configurar";
    public const string FelSimular="fel.conexion.simular";
    public const string ConfiguracionVentasAdministrar="contabilidad.ventas.configurar";
    public const string CobrosVentaVer="ventas.cobros.ver";
    public const string CobrosVentaCrear="ventas.cobros.crear";
    public const string CobrosVentaRevertir="ventas.cobros.revertir";
    public const string CotizacionesVer = "ventas.cotizaciones.ver";
    public const string CotizacionesEditar = "ventas.cotizaciones.editar";
    public const string CotizacionesConfirmar = "ventas.cotizaciones.confirmar";
    public const string CotizacionesAnular = "ventas.cotizaciones.anular";
    public const string OrdenesVer = "ventas.ordenes.ver";
    public const string OrdenesEditar = "ventas.ordenes.editar";
    public const string OrdenesConfirmar = "ventas.ordenes.confirmar";
    public const string OrdenesAnular = "ventas.ordenes.anular";
    public const string PuntoVentaUsar = "ventas.pos.usar";
    public const string CotizacionesConvertir = "ventas.cotizaciones.convertir";
    public const string ClientesVer = "ventas.clientes.ver";
    public const string ClientesCrear = "ventas.clientes.crear";
    public const string ClientesEditar = "ventas.clientes.editar";
    public const string BancosVer = "contabilidad.bancos.ver";
    public const string BancosAdministrar = "contabilidad.bancos.administrar";
    public const string ConciliacionesVer = "contabilidad.conciliaciones.ver";
    public const string ConciliacionesEditar = "contabilidad.conciliaciones.editar";
    public const string ConciliacionesCerrar = "contabilidad.conciliaciones.cerrar";
    public const string ConciliacionesReabrir = "contabilidad.conciliaciones.reabrir";
    public const string AnticiposProveedorVer = "compras.anticipos.ver";
    public const string AnticiposProveedorCrear = "compras.anticipos.crear";
    public const string AnticiposProveedorAplicar = "compras.anticipos.aplicar";
    public const string AnticiposProveedorRevertir = "compras.anticipos.revertir";
    public const string SaldosProveedorVer = "compras.saldos.ver";
    public const string SaldosProveedorAplicar = "compras.saldos.aplicar";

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
    new("educacion.ver", "Consultar estudiantes y saldos", "Educación", "Ver estudiantes, mensualidades, mora y recibos de la empresa."),
    new("educacion.estudiantes", "Administrar estudiantes", "Educación", "Registrar y actualizar estudiantes y sus preferencias de aviso."),
    new("educacion.carreras", "Administrar carreras y tarifas", "Educación", "Configurar carreras y mensualidades sin modificar cargos anteriores."),
    new("educacion.cargos", "Generar mensualidades", "Educación", "Registrar cargos mensuales por estudiante."),
    new("educacion.cobrar", "Cobrar colegiaturas", "Educación", "Registrar pagos separados de mensualidad y mora."),
    new("educacion.anular", "Anular cobros y cargos", "Educación", "Anular operaciones justificadas en períodos abiertos."),
    new("educacion.recordatorios", "Enviar recordatorios educativos", "Educación", "Autorizar el remitente de recordatorios diarios de colegiaturas."),
    new("rh.portal","Acceder a mis solicitudes y horas extras","Recursos Humanos","Consultar únicamente las solicitudes del empleado vinculado a su usuario."),
    new("rh.jefe","Autorizar solicitudes del área","Recursos Humanos","Primera autorización de solicitudes dirigidas al jefe configurado."),
    new("rh.organizacion.ver","Consultar departamentos y puestos","Recursos Humanos","Consultar departamentos y puestos de la empresa autorizada."),
    new("rh.organizacion.editar","Administrar departamentos y puestos","Recursos Humanos","Administrar departamentos y puestos de la empresa autorizada."),
    new("rh.empleados.ver","Consultar expedientes de empleados","Recursos Humanos","Consultar expedientes de empleados de la empresa autorizada."),
    new("rh.empleados.editar","Registrar y editar empleados","Recursos Humanos","Registrar y editar empleados de la empresa autorizada."),
    new("rh.empleados.baja","Registrar bajas de empleados","Recursos Humanos","Registrar bajas de empleados de la empresa autorizada."),
    new("rh.contratos.ver","Consultar contratos y salarios","Recursos Humanos","Consultar contratos y salarios de la empresa autorizada."),
    new("rh.contratos.editar","Registrar y cerrar contratos","Recursos Humanos","Registrar y cerrar contratos de la empresa autorizada."),
    new("rh.solicitudes.ver","Consultar permisos y vacaciones","Recursos Humanos","Consultar permisos y vacaciones de la empresa autorizada."),
    new("rh.solicitudes.editar","Registrar solicitudes","Recursos Humanos","Registrar solicitudes de la empresa autorizada."),
    new("rh.solicitudes.aprobar","Aprobar solicitudes y ajustes de vacaciones","Recursos Humanos","Aprobar solicitudes y ajustes de vacaciones de la empresa autorizada."),
    new("rh.asistencia.ver","Consultar asistencia","Recursos Humanos","Consultar asistencia de la empresa autorizada."),
    new("rh.asistencia.editar","Registrar y corregir asistencia","Recursos Humanos","Registrar y corregir asistencia de la empresa autorizada."),
    new("rh.expediente.ver","Consultar documentos laborales","Recursos Humanos","Consultar documentos laborales de la empresa autorizada."),
    new("rh.expediente.editar","Incorporar documentos laborales","Recursos Humanos","Incorporar documentos laborales de la empresa autorizada."),
    new("rh.reclutamiento.ver","Consultar vacantes y candidatos","Recursos Humanos","Consultar vacantes y candidatos de la empresa autorizada."),
    new("rh.reclutamiento.editar","Administrar vacantes y candidatos","Recursos Humanos","Administrar vacantes y candidatos de la empresa autorizada."),
    new("rh.desarrollo.ver","Consultar capacitaciones y evaluaciones","Recursos Humanos","Consultar capacitaciones y evaluaciones de la empresa autorizada."),
    new("rh.desarrollo.editar","Registrar capacitaciones y evaluaciones","Recursos Humanos","Registrar capacitaciones y evaluaciones de la empresa autorizada."),
    new("rh.nomina.ver","Consultar nóminas y sueldos","Recursos Humanos","Consultar nóminas y sueldos de la empresa autorizada."),
    new("rh.nomina.editar","Preparar nómina","Recursos Humanos","Preparar nómina de la empresa autorizada."),
    new("rh.nomina.aprobar","Aprobar nómina y registrar referencia de pago","Recursos Humanos","Aprobar nómina y registrar referencia de pago de la empresa autorizada."),
    new("rh.auditoria.ver","Consultar historial de RH","Recursos Humanos","Consultar historial de RH de la empresa autorizada."),
    new(AgendaVer,"Consultar calendario general","Agenda","Consulta citas y recordatorios de la empresa."),
    new(AgendaEditar,"Programar citas y recordatorios","Agenda","Crea, edita y cancela eventos del calendario."),
    new(ConsultasMedicos,"Médicos: mediciones e IMC","Consultas","Permite consultar y registrar peso, estatura e IMC; exige las mediciones en cada consulta."),
    new(ConsultasOptica,"Óptica: graduación y lentes","Consultas","Permite consultar y registrar graduación y lentes en el recetario."),
    new(ConsultasVer,"Consultar pacientes y recetario","Consultas","Accede a los expedientes de consultas y recetario."),
    new(ConsultasEditar,"Registrar pacientes y consultas","Consultas","Registra pacientes, citas de consulta y recetario."),
    new(ActivosCapitalizar,"Configurar y capitalizar activos fijos","Contabilidad","Transfiere unidades de inventario al activo y configura su depreciación."),
    new(ActivosDepreciar,"Registrar depreciación de activos fijos","Contabilidad","Revisa y contabiliza meses completos sin duplicados."),
    new(ActivosBajaContable,"Registrar bajas contables de activos fijos","Contabilidad","Retira costo y depreciación y reconoce recuperación y resultado."),
    new(ActivosVer,"Ver activos fijos y responsables","Contabilidad","Consulta equipos individuales e historial de custodia."),
    new(ActivosRegistrar,"Registrar activos fijos y bajas de control","Contabilidad","Registra fichas individuales y bajas administrativas; no genera asientos."),
    new(ActivosAsignar,"Asignar y recibir activos fijos","Contabilidad","Entrega y recibe equipos asignados a empleados."),
    new(ActivosEmpleados,"Administrar empleados de activos fijos","Contabilidad","Registra y actualiza empleados responsables de equipos."),
    new(TiposArticuloConfigurar,"Configurar tipos de artículos","Inventario","Permite crear tipos y definir sus prefijos y numeración."),
    new(ProduccionVer,"Consultar producción","Producción","Consulta recetas y órdenes de producción."),
    new(ProduccionRecetas,"Crear y editar recetas","Producción","Define materiales por unidad de producto terminado."),
    new(ProduccionCrear,"Crear órdenes de producción","Producción","Reserva los materiales para producir."),
    new(ProduccionConfirmar,"Confirmar producción","Producción","Consume materiales e ingresa producto terminado con costo."),
    new(ProduccionAnular,"Anular producción","Producción","Libera reservas o revierte una producción sin movimientos posteriores."),
    new(TarjetasVer,"Consultar liquidaciones de tarjetas","Ventas","Consulta cobros pendientes y liquidaciones bancarias."),
    new(TarjetasLiquidar,"Liquidar cobros con tarjeta","Ventas","Registra depósito, comisión y retención del procesador."),
    new(TarjetasAnular,"Anular liquidaciones de tarjetas","Ventas","Revierte la liquidación con motivo sin reabrir deuda del cliente."),
    new(FelVer,"Consultar preparación FEL","FEL","Consultar estado de conexión y documentos pendientes, sin ver credenciales."),
    new(FelConfigurar,"Configurar conexión FEL","FEL","Guardar proveedor, establecimiento y credenciales protegidas por empresa."),
    new(FelSimular,"Simular documentos FEL","FEL","Revisar documentos localmente sin envíos ni validez fiscal."),
    new(ConfiguracionVentasAdministrar,"Configurar contabilidad de ventas","Contabilidad","Administrar las cuentas de ventas, clientes y medios de pago; reservado al responsable contable."),
    new(CobrosVentaVer,"Consultar cuentas por cobrar","Ventas","Consulta saldos y cobros por cliente."),
    new(CobrosVentaCrear,"Registrar ventas y cobros","Ventas","Registra asientos de venta y cobros."),
    new(CobrosVentaRevertir,"Revertir cobros","Ventas","Revierte cobros con motivo y auditoría."),
    new(CotizacionesVer, "Consultar cotizaciones", "Ventas", "Consultar documentos comerciales de la empresa."),
    new(CotizacionesEditar, "Crear y editar cotizaciones", "Ventas", "Crear y editar documentos comerciales de la empresa."),
    new(CotizacionesConfirmar, "Confirmar cotizaciones", "Ventas", "Confirmar documentos comerciales de la empresa."),
    new(CotizacionesAnular, "Anular cotizaciones", "Ventas", "Anular documentos comerciales de la empresa."),
    new(OrdenesVer, "Consultar ordenes", "Ventas", "Consultar documentos comerciales de la empresa."),
    new(OrdenesEditar, "Crear y editar ordenes", "Ventas", "Crear y editar documentos comerciales de la empresa."),
    new(OrdenesConfirmar, "Confirmar ordenes", "Ventas", "Confirmar documentos comerciales de la empresa."),
    new(OrdenesAnular, "Anular ordenes", "Ventas", "Anular documentos comerciales de la empresa."),
    new(PuntoVentaUsar, "Usar punto de venta", "Ventas", "Cobrar ventas directas desde la caja."),
    new(CotizacionesConvertir, "Convertir cotizaciones a órdenes", "Ventas", "Crear una orden vinculada a su cotización."),
    new(ClientesVer, "Ver clientes", "Ventas", "Consultar clientes de la empresa."),
    new(ClientesCrear, "Crear clientes", "Ventas", "Registrar datos y condiciones de crédito."),
    new(ClientesEditar, "Editar clientes", "Ventas", "Modificar o desactivar clientes."),
    new(BancosVer, "Ver cuentas bancarias", "Contabilidad", "Consultar cuentas vinculadas al libro."),
    new(BancosAdministrar, "Configurar cuentas bancarias", "Contabilidad", "Registrar cuentas bancarias GTQ."),
    new(ConciliacionesVer, "Ver conciliaciones bancarias", "Contabilidad", "Consultar conciliaciones y auditoría."),
    new(ConciliacionesEditar, "Editar conciliaciones bancarias", "Contabilidad", "Guardar extractos y coincidencias en borradores."),
    new(ConciliacionesCerrar, "Cerrar conciliaciones bancarias", "Contabilidad", "Revisar y confirmar cierres."),
    new(ConciliacionesReabrir, "Reabrir conciliaciones bancarias", "Contabilidad", "Reabrir con motivo y conservar el historial."),
    new(AnticiposProveedorVer, "Ver anticipos a proveedores", "Compras", "Consultar anticipos y aplicaciones."),
    new(AnticiposProveedorCrear, "Registrar anticipos a proveedores", "Compras", "Revisar y contabilizar anticipos sin factura."),
    new(AnticiposProveedorAplicar, "Aplicar anticipos a proveedores", "Compras", "Revisar y aplicar anticipos disponibles."),
    new(AnticiposProveedorRevertir, "Revertir anticipos a proveedores", "Compras", "Revertir registros y aplicaciones con motivo y auditoría."),
    new(
        SaldosProveedorVer,
        "Ver aplicaciones de saldos a favor",
        "Compras",
        "Consultar saldos a favor y aplicaciones entre facturas del mismo proveedor."),

    new(
        SaldosProveedorAplicar,
        "Aplicar saldos a favor",
        "Compras",
        "Revisar y aplicar saldos a favor entre facturas del mismo proveedor y moneda."),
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

