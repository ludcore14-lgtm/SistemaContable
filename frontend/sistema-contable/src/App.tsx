import { BotonChat, VentanaChat, type EstadoChat } from './features/chat/ChatPage'
import LicenciasPage, { LicenciaAviso } from './features/seguridad/LicenciasPage'
import RhPortalPage from './features/rh/RhPortalPage'
import RecursosHumanosPage from './features/rh/RecursosHumanosPage'
import type {VistaRh} from './features/rh/RecursosHumanosPage'
import RespaldosPage from './features/seguridad/RespaldosPage'
import DiagnosticoPage from './features/seguridad/DiagnosticoPage'
import AdministrarReportesPage from './features/reportes/AdministrarReportesPage'
import CatalogoReportesPage from './features/reportes/CatalogoReportesPage'
import ResumenPeriodoPage from './features/reportes/ResumenPeriodoPage'
import LimitePantalla from './components/LimitePantalla'
import {nuevoId} from './utils/identificadores'
import ConsultasMovilesPage from './features/movil/ConsultasMovilesPage'
import PerfilUsuario from './components/PerfilUsuario'
import CampanaAvisos from './components/CampanaAvisos'
import KenseiCargando from './components/KenseiCargando'
import CorreoPage from './features/correo/CorreoPage'
import ImagenEmpresa from './components/ImagenEmpresa'
import InicioPage from './features/inicio/InicioPage'
import CarrerasEducacion from './features/educacion/CarrerasEducacion'
import EducacionPage from './features/educacion/EducacionPage'
import ConsultasPage from './features/consultas/ConsultasPage'
import ActivosFijosPage from './features/contabilidad/ActivosFijosPage'
import TiposArticuloPage from './features/inventario/TiposArticuloPage'
import ProduccionPage from './features/produccion/ProduccionPage'
import LiquidacionesTarjetaPage from './features/ventas/LiquidacionesTarjetaPage'
import FelPage from './features/ventas/FelPage'
import NotasCreditoVentaPage from './features/ventas/NotasCreditoVentaPage'
import AnticiposClientePage from './features/ventas/AnticiposClientePage'
import ConfiguracionVentasPage from './features/ventas/ConfiguracionVentasPage'
import CobrosVentaPage from './features/ventas/CobrosVentaPage'
import FacturacionVentaPage from './features/ventas/FacturacionVentaPage'
import PuntoVentaPage from './features/ventas/PuntoVentaPage'
import VentasPendientesPosPage from './features/ventas/VentasPendientesPosPage'
import DespachoPosPage from './features/ventas/DespachoPosPage'
import TiendaPublicaPage from './features/tienda/TiendaPublicaPage'
import TiendaPedidosPage from './features/tienda/TiendaPedidosPage'
import TiendaConfiguracionPage from './features/tienda/TiendaConfiguracionPage'
import EntregasVentaPage from './features/ventas/EntregasVentaPage'
import DocumentosVentaPage from './features/ventas/DocumentosVentaPage'
import type { DocumentoVenta } from './features/ventas/DocumentosVentaPage'
import ClientesPage from './features/ventas/ClientesPage'
import ConciliacionesPage from './features/conciliaciones/ConciliacionesPage'
import { useEffect, useState } from 'react'
import AnticiposProveedorPage from './features/compras/AnticiposProveedorPage'
import NotasCreditoPage from './features/compras/NotasCreditoPage'
import EstadoProveedorPage from './features/compras/EstadoProveedorPage'
import PagosProveedorPage from './features/compras/PagosProveedorPage'
import FacturasCompraPage from './features/compras/FacturasCompraPage'
import ProveedoresPage from './features/compras/ProveedoresPage'
import EmpresasPage from './features/empresas/EmpresasPage'
import CuentasPage from './features/cuentas/CuentasPage'
import AsientosPage from './features/asientos/AsientosPage'
import LibrosPage from './features/libros/LibrosPage'
import ContabilidadInventarioPage from './features/inventario/ContabilidadInventarioPage'
import ValoracionPage from './features/inventario/ValoracionPage'
import KardexPage from './features/inventario/KardexPage'
import MovimientosPage from './features/inventario/MovimientosPage'
import InventarioPage from './features/inventario/InventarioPage'
import LoginPage from './features/seguridad/LoginPage'
import AdministracionPage from './features/seguridad/AdministracionPage'
import MenuLateral from './features/seguridad/MenuLateral'
import type { Pagina } from './features/seguridad/MenuLateral'
import BusquedaGlobal from './features/seguridad/BusquedaGlobal'
import { guardarSesion, obtenerSesion, puede } from './api/sesion'
import './App.css'
import './components/documentosOperacion.css'
import './nexora-tema.css'
import './botones-modulos.css'

const vistasRh:Partial<Record<Pagina,VistaRh>>={'rhEmpleados':'empleados','rhOrganizacion':'organizacion','rhContratos':'contratos','rhSolicitudes':'solicitudes','rhAsistencia':'asistencia','rhExpediente':'expediente','rhReclutamiento':'reclutamiento','rhDesarrollo':'desarrollo','rhNomina':'nomina','rhAuditoria':'auditoria'}
const modulosReportes: Partial<Record<Pagina,string>> = {'reportesRh':'Recursos Humanos', 'reportesAgenda': 'Agenda', 'reportesClientes': 'Clientes / proveedores', 'reportesVentas': 'Ventas', 'reportesCompras': 'Compras', 'reportesProduccion': 'Produccion', 'reportesFel': 'FEL', 'reportesContabilidad': 'Contabilidad', 'reportesInventarios': 'Inventarios', 'reportesConsultas': 'Consultas'}

type Page = Pagina
export default function App() {
  const [trabajando,setTrabajando]=useState(false)
  useEffect(()=>{let timer:ReturnType<typeof setTimeout>|undefined;const cambiar=(event:Event)=>{const count=(event as CustomEvent<number>).detail;if(count>0){if(timer)clearTimeout(timer);timer=setTimeout(()=>setTrabajando(true),900)}else{if(timer)clearTimeout(timer);setTrabajando(false)}};window.addEventListener('kensei-request-count',cambiar);return()=>{if(timer)clearTimeout(timer);window.removeEventListener('kensei-request-count',cambiar)}},[])
  const [, actualizarLicencia] = useState(0)
  useEffect(() => { const actualizar = () => actualizarLicencia(v => v + 1); window.addEventListener('licencia-cambio', actualizar); return () => window.removeEventListener('licencia-cambio', actualizar) }, [])
  const [sesion, setSesion] = useState(obtenerSesion)
  useEffect(() => { const update = () => setSesion(obtenerSesion()); window.addEventListener('sesion-renovada', update); return () => window.removeEventListener('sesion-renovada', update) }, [])
  const [estadoChat, setEstadoChat] = useState<EstadoChat>('cerrado')
  useEffect(() => { setEstadoChat('cerrado') }, [sesion?.usuarioId, sesion?.empresaId])
  const [page, setPage] = useState<Page>(() => window.matchMedia('(max-width: 760px)').matches ? 'movil' : 'inicio')
  const [ordenParaFacturar, setOrdenParaFacturar] = useState<{id:string;clave:string}|null>(null)
  const [cotizacionParaOrden, setCotizacionParaOrden] = useState<{documento:DocumentoVenta;clave:string}|null>(null)
  const [menuAbierto, setMenuAbierto] = useState(() => !window.matchMedia('(max-width: 760px)').matches)
  useEffect(() => { const update = () => { setSesion(obtenerSesion()); setPage(window.matchMedia('(max-width: 760px)').matches ? 'movil' : 'inicio'); setMenuAbierto(!window.matchMedia('(max-width: 760px)').matches) }; window.addEventListener('sesion-cambio', update); return () => window.removeEventListener('sesion-cambio', update) }, [])
  useEffect(() => { if (!sesion) return; const exp = JSON.parse(atob(sesion.token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))).exp as number; const timer = window.setTimeout(() => guardarSesion(null), Math.max(0, exp * 1000 - Date.now())); return () => window.clearTimeout(timer) }, [sesion])
  useEffect(() => {
    if (!sesion) return
    const limite = 10 * 60 * 1000
    let ultimo = Date.now(); let timer: ReturnType<typeof setTimeout>
    const revisar = () => { if (Date.now() - ultimo >= limite) guardarSesion(null) }
    const actividad = () => { if (Date.now() - ultimo >= limite) { guardarSesion(null); return }; ultimo = Date.now(); clearTimeout(timer); timer = setTimeout(revisar, limite) }
    const eventos = ['pointerdown', 'keydown', 'scroll', 'touchstart']
    timer = setTimeout(revisar, limite)
    eventos.forEach(e => window.addEventListener(e, actividad, { passive: true }))
    document.addEventListener('visibilitychange', revisar)
    return () => { clearTimeout(timer); eventos.forEach(e => window.removeEventListener(e, actividad)); document.removeEventListener('visibilitychange', revisar) }
  }, [sesion])
  const tienda = window.location.pathname.match(/^\/tienda\/([A-Za-z0-9-]{2,64})\/?$/)
  if (tienda) return <TiendaPublicaPage codigo={tienda[1].toUpperCase()} />
  if (!sesion) return <><LoginPage/><KenseiCargando visible={trabajando}/></>
  const navegar = (p: Page) => { if (p === 'chat') { setEstadoChat('abierto'); if (window.matchMedia('(max-width: 760px)').matches) setMenuAbierto(false); return }; setPage(p); if (window.matchMedia('(max-width: 760px)').matches) setMenuAbierto(false) }
  const available = ([
    {id:'reporteVentas',label:'Reporte de ventas',visible:puede('ventas.ordenes.ver')},
    {id:'reporteCompras',label:'Reporte de compras',visible:puede('compras.facturas.ver')},
    {id:'movil',label:'Consultas móviles',visible:!!sesion.empresaId},
    {id:'agenda',label:'Calendario y recordatorios',visible:puede('agenda.ver')},
    {id:'reportesAgenda',label:'Reportes de agenda',visible:puede('agenda.ver')},
    {id:'reportesClientes',label:'Reportes',visible:puede('ventas.clientes.ver') || puede('compras.proveedores.ver')},
    {id:'reportesVentas',label:'Reportes',visible:puede('ventas.ordenes.ver') || puede('ventas.cotizaciones.ver') || puede('ventas.cobros.ver') || puede('ventas.tarjetas.ver')},
    {id:'reportesCompras',label:'Reportes',visible:puede('compras.facturas.ver') || puede('compras.pagos.ver') || puede('compras.estado.ver')},
    {id:'reportesProduccion',label:'Reportes',visible:puede('produccion.ver')},
    {id:'reportesFel',label:'Reportes',visible:puede('fel.conexion.ver')},
    {id:'reportesContabilidad',label:'Reportes',visible:puede('contabilidad.asientos.ver') || puede('contabilidad.cuentas.ver') || puede('contabilidad.activos.ver')},
    {id:'reportesInventarios',label:'Reportes',visible:puede('inventario.catalogo.ver') || puede('inventario.movimientos.ver') || puede('inventario.valoracion.ver')},
    {id:'rhPortal',label:'Mi portal y autorizaciones',visible:puede('rh.portal')||puede('rh.jefe')},
    {id:'rhEmpleados',label:'Empleados',visible:puede('rh.empleados.ver')},
    {id:'rhOrganizacion',label:'Departamentos y puestos',visible:puede('rh.organizacion.ver')},
    {id:'rhContratos',label:'Contratos y salarios',visible:puede('rh.contratos.ver')},
    {id:'rhSolicitudes',label:'Vacaciones y permisos',visible:puede('rh.solicitudes.ver')},
    {id:'rhAsistencia',label:'Asistencia',visible:puede('rh.asistencia.ver')},
    {id:'rhExpediente',label:'Expedientes laborales',visible:puede('rh.expediente.ver')},
    {id:'rhReclutamiento',label:'Vacantes y candidatos',visible:puede('rh.reclutamiento.ver')},
    {id:'rhDesarrollo',label:'Capacitaciones y evaluaciones',visible:puede('rh.desarrollo.ver')},
    {id:'rhNomina',label:'Nómina y prestaciones',visible:puede('rh.nomina.ver')},
    {id:'rhAuditoria',label:'Historial de RH',visible:puede('rh.auditoria.ver')},
    {id:'reportesRh',label:'Reportes',visible:Object.values(vistasRh).some(v=>puede(`rh.${v}.ver`))},
    {id:'respaldos',label:'Respaldos y recuperación',visible:sesion.esSuperUsuario},
    {id:'chat',label:'Mensajes y soporte',visible:!!sesion.empresaId},
    {id:'licencia',label:'Licencia y suscripción',visible:!!sesion.empresaId},
    {id:'diagnostico',label:'Diagnóstico del sistema',visible:sesion.esSuperUsuario},
    {id:'reportesAdministracion',label:'Administrar reportes',visible:sesion.esSuperUsuario},
    {id:'reportesConsultas',label:'Reportes',visible:puede('consultas.ver')},
    {id:'educacion',label:'Estudiantes y colegiaturas',visible:puede('educacion.ver')},
    {id:'educacionCarreras',label:'Carreras y tarifas',visible:puede('educacion.ver')},
    {id:'consultas',label:'Pacientes, consultas y recetario',visible:puede('consultas.ver')},
    {id:'activosFijos',label:'Activos fijos',visible:puede('contabilidad.activos.ver')},
    {id:'tiposArticulo',label:'Tipos de artículos',visible:puede('inventario.tipos.configurar')},
    {id:'produccion',label:'Recetas y órdenes',visible:puede('produccion.ver')},
    {id:'liquidacionesTarjeta',label:'Liquidaciones de tarjetas',visible:puede('ventas.tarjetas.ver')},
    {id:'fel',label:'Conexión y pruebas',visible:puede('fel.conexion.ver')},
    {id:'configuracionVentas',label:'Configuración contable de ventas',visible:puede('contabilidad.ventas.configurar')},
    {id:'notasCreditoVenta',label:'Devoluciones y notas de crédito',visible:puede('ventas.cobros.ver')},
    {id:'anticiposCliente',label:'Anticipos de clientes',visible:puede('ventas.cobros.ver')},
    {id:'cobrosVenta',label:'Cuentas por cobrar y cobros',visible:puede('ventas.cobros.ver')},
    {id:'puntoVenta',label:'Punto de venta',visible:puede('ventas.pos.usar')},
    {id:'ventasPendientesPos',label:'Ventas pendientes',visible:puede('ventas.pos.usar')},
    {id:'despachoPos',label:'Despacho POS',visible:puede('ventas.pos.usar')||puede('ventas.ordenes.ver')},
    {id:'tiendaPedidos',label:'Pedidos de tienda',visible:puede('ventas.ordenes.ver')},
    {id:'tiendaConfiguracion',label:'Tienda, ofertas e integraciones',visible:puede('ventas.ordenes.editar')},
    { id: 'facturacionVenta', label: 'Facturación', visible: puede('ventas.ordenes.ver') },
    { id: 'entregasVenta', label: 'Entregas de ventas', visible: puede('ventas.ordenes.ver') },
    { id: 'cotizaciones', label: 'Cotizaciones', visible: puede('ventas.cotizaciones.ver') },
    { id: 'ordenesVenta', label: 'Órdenes de venta', visible: puede('ventas.ordenes.ver') },
    { id: 'correo', label: sesion.esSuperUsuario?'Correo por usuario':'Envíos por correo', visible: !!sesion.empresaId },
    { id: 'clientes', label: 'Clientes', visible: puede('ventas.clientes.ver') },
    { id: 'conciliaciones', label: 'Conciliaciones bancarias', visible: puede('contabilidad.conciliaciones.ver') },
    { id: 'anticiposProveedor', label: 'Anticipos a proveedores', visible: puede('compras.anticipos.ver') },
    { id: 'notasCredito', label: 'Devoluciones y notas de crédito', visible: puede('compras.notas.ver') },
    { id: 'estadoProveedor', label: 'Estado de cuenta por proveedor', visible: puede('compras.estado.ver') },
    { id: 'pagosProveedor', label: 'Pagos a proveedores', visible: puede('compras.pagos.ver') },
    { id: 'facturasCompra', label: 'Facturas de compra', visible: puede('compras.facturas.ver') },
    { id: 'proveedores', label: 'Proveedores', visible: puede('compras.proveedores.ver') },
    { id: 'inicio', label: 'Inicio', visible: true },
    { id: 'cuentas', label: 'Plan de cuentas', visible: puede('contabilidad.cuentas.ver') },
    { id: 'empresas', label: 'Empresas', visible: sesion.esSuperUsuario },
    { id: 'asientos', label: 'Asientos', visible: puede('contabilidad.asientos.ver') },
    { id: 'libros', label: 'Libros contables', visible: puede('contabilidad.asientos.ver') && puede('contabilidad.cuentas.ver') },
    { id: 'movimientos', label: 'Movimientos de bodega', visible: puede('inventario.movimientos.ver') },
    { id: 'integracion', label: 'Integración contable', visible: puede('inventario.contabilidad.ver') },
    { id: 'valoracion', label: 'Costos y valoración', visible: puede('inventario.valoracion.ver') },
    { id: 'kardex', label: 'Kardex por artículo', visible: puede('inventario.movimientos.ver') },
    { id: 'ajustes', label: 'Ajustes de inventario', visible: puede('inventario.ajustes.ver') },
    { id: 'inventario', label: 'Artículos', visible: puede('inventario.catalogo.ver') },
    { id: 'unidadesInventario', label: 'Unidades de medida', visible: puede('inventario.catalogo.ver') },
    { id: 'bodegasInventario', label: 'Bodegas', visible: puede('inventario.catalogo.ver') },
    { id: 'usuarios', label: 'Usuarios', visible: sesion.esSuperUsuario },
    { id: 'roles', label: 'Roles y permisos', visible: sesion.esSuperUsuario },
  ] satisfies { id: Page; label: string; visible: boolean }[]).filter(x => x.visible)
  const active = available.some(x => x.id === page) ? page : available[0]?.id
  const moduloReporte = active ? modulosReportes[active] : undefined
  return <div className={`application-layout ${menuAbierto ? '' : 'menu-closed'}`}>
    {menuAbierto && <button className="menu-movil-fondo" aria-label="Cerrar menú" onClick={() => setMenuAbierto(false)}/>}
    {menuAbierto && <MenuLateral opciones={available} activa={active} navegar={p=>{setOrdenParaFacturar(null);setCotizacionParaOrden(null);navegar(p)}} usuario={sesion.nombreUsuario} salir={() => guardarSesion(null)} />}
    <div className="application-content"><header className="application-header"><button aria-label={menuAbierto ? 'Ocultar menú' : 'Mostrar menú'} aria-expanded={menuAbierto} onClick={() => setMenuAbierto(v => !v)}>☰ Menú</button><p>{(active&&vistasRh[active]?'Recursos Humanos':moduloReporte) ?? (active === 'reporteVentas' ? 'Ventas' : active === 'reporteCompras' ? 'Compras' : active === 'correo' ? 'Administración' : active === 'clientes' || active === 'proveedores' ? 'Clientes / proveedores' : (active === 'anticiposProveedor' || active === 'notasCredito' || active === 'estadoProveedor' || active === 'facturasCompra' || active === 'pagosProveedor') ? 'Compras' : (active === 'puntoVenta' || active === 'ventasPendientesPos' || active === 'despachoPos' || active === 'tiendaPedidos' || active === 'tiendaConfiguracion' || active === 'liquidacionesTarjeta' || active === 'notasCreditoVenta' || active === 'anticiposCliente' || active === 'cobrosVenta' || active === 'facturacionVenta' || active === 'entregasVenta' || active === 'cotizaciones' || active === 'ordenesVenta') ? 'Ventas' : active === 'educacion' || active === 'educacionCarreras' ? 'Educación' : active === 'agenda' ? 'Agenda' : active === 'consultas' || active === 'reportesConsultas' ? 'Consultas' : active === 'produccion' ? 'Producción' : active === 'fel' ? 'FEL' : active === 'inicio' || active === 'movil' ? 'KENSEI ERP' : active === 'chat' || active === 'licencia' || active === 'usuarios' || active === 'roles' || active === 'empresas' || active === 'reportesAdministracion' || active === 'diagnostico' || active === 'respaldos' ? 'Administración' : (active === 'tiposArticulo' || active === 'inventario' || active === 'unidadesInventario' || active === 'bodegasInventario' || active === 'movimientos' || active === 'ajustes' || active === 'kardex' || active === 'valoracion' || active === 'integracion') ? 'Inventarios' : 'Contabilidad')} <span aria-hidden="true">/</span> <strong>{available.find(x => x.id === active)?.label ?? 'Inicio'}</strong></p><BusquedaGlobal opciones={available} navegar={p=>{setOrdenParaFacturar(null);setCotizacionParaOrden(null);navegar(p)}}/><BotonChat key={sesion.usuarioId+sesion.empresaId} abrir={()=>navegar('chat')}/><CampanaAvisos key={sesion.usuarioId+sesion.empresaId} navegar={p=>{setOrdenParaFacturar(null);setCotizacionParaOrden(null);navegar(p)}}/><PerfilUsuario key={sesion.usuarioId}/></header>
    <div className="session-company"><ImagenEmpresa/><span>Empresa activa</span><strong>{sesion.empresas.find(x => x.id === sesion.empresaId)?.nombre ?? 'Sin empresa seleccionada'}</strong><small>Para cambiar de empresa, cierra sesión e ingresa nuevamente.</small></div>
    <div className="modulo-transicion" key={`${sesion.usuarioId}-${sesion.empresaId ?? ''}-${active}`}>
      <LimitePantalla titulo={available.find(x=>x.id===active)?.label??'la pantalla'}>
      <LicenciaAviso key={sesion.empresaId}/>{active === 'licencia' ? <LicenciasPage key={sesion.empresaId}/> : active==='rhPortal' ? <RhPortalPage key={sesion.empresaId}/> : active&&vistasRh[active] ? <RecursosHumanosPage key={sesion.empresaId+active} vista={vistasRh[active]}/> : active === 'respaldos' ? <RespaldosPage/> : active === 'diagnostico' ? <DiagnosticoPage/> : active === 'reportesAdministracion' ? <AdministrarReportesPage/> : moduloReporte ? <CatalogoReportesPage key={sesion.empresaId+moduloReporte} modulo={moduloReporte} navegar={navegar}/> : active === 'reporteVentas' ? <ResumenPeriodoPage key="Ventas" tipo="Ventas"/> : active === 'reporteCompras' ? <ResumenPeriodoPage key="Compras" tipo="Compras"/> : active === 'movil' ? <ConsultasMovilesPage/> : active === 'inicio' ? <InicioPage navegar={setPage} /> : active === 'usuarios' || active === 'roles' ? <AdministracionPage key={active} vista={active} /> : active === 'empresas' ? <EmpresasPage /> : !sesion.empresaId ? <main className="app-shell documento-operacion"><h1>Bienvenido, {sesion.nombre}</h1><p>{sesion.empresas.length ? 'Selecciona una empresa para trabajar.' : 'Todavía no tienes empresas asignadas. Contacta al SuperUsuario.'}</p></main> : active === 'correo' ? <CorreoPage/> : active === 'agenda' ? <InicioPage soloAgenda navegar={setPage} /> : active === 'educacionCarreras' ? <CarrerasEducacion key={sesion.empresaId}/> : active === 'educacion' ? <EducacionPage key={sesion.empresaId}/> : active === 'consultas' ? <ConsultasPage /> : active === 'activosFijos' ? <ActivosFijosPage /> : active === 'tiposArticulo' ? <TiposArticuloPage /> : active === 'produccion' ? <ProduccionPage /> : active === 'puntoVenta' ? <PuntoVentaPage/> : active === 'ventasPendientesPos' ? <VentasPendientesPosPage/> : active === 'despachoPos' ? <DespachoPosPage/> : active === 'tiendaPedidos' ? <TiendaPedidosPage/> : active === 'tiendaConfiguracion' ? <TiendaConfiguracionPage/> : active === 'liquidacionesTarjeta' ? <LiquidacionesTarjetaPage /> : active === 'fel' ? <FelPage /> : active === 'configuracionVentas' ? <ConfiguracionVentasPage /> : active === 'notasCreditoVenta' ? <NotasCreditoVentaPage /> : active === 'anticiposCliente' ? <AnticiposClientePage /> : active === 'cobrosVenta' ? <CobrosVentaPage /> : active === 'facturacionVenta' ? <FacturacionVentaPage key={ordenParaFacturar?.clave ?? "menu"} ordenInicial={ordenParaFacturar?.id} /> : active === 'entregasVenta' ? <EntregasVentaPage /> : active === 'cotizaciones' ? <DocumentosVentaPage key="cotizaciones" tipo="Cotizacion" generarOrden={documento=>{setCotizacionParaOrden({documento,clave:nuevoId()});setPage("ordenesVenta")}} /> : active === 'ordenesVenta' ? <DocumentosVentaPage key={cotizacionParaOrden?.clave ?? "ordenes"} tipo="Orden" cotizacionInicial={cotizacionParaOrden?.documento} generarFactura={id=>{setOrdenParaFacturar({id,clave:nuevoId()});setPage("facturacionVenta")}} /> : active === 'clientes' ? <ClientesPage /> : active === 'conciliaciones' ? <ConciliacionesPage /> : active === 'anticiposProveedor' ? <AnticiposProveedorPage /> : active === 'notasCredito' ? <NotasCreditoPage /> : active === 'estadoProveedor' ? <EstadoProveedorPage /> : active === 'pagosProveedor' ? <PagosProveedorPage /> : active === 'facturasCompra' ? <FacturasCompraPage /> : active === 'proveedores' ? <ProveedoresPage /> : active === 'asientos' ? <AsientosPage /> : active === 'libros' ? <LibrosPage /> : active === 'integracion' ? <ContabilidadInventarioPage /> : active === 'valoracion' ? <ValoracionPage /> : active === 'kardex' ? <KardexPage /> : active === 'ajustes' ? <MovimientosPage key="ajustes" ajustes /> : active === 'movimientos' ? <MovimientosPage key="movimientos" /> : active === 'inventario' ? <InventarioPage tipoInicial='productos' /> : active === 'unidadesInventario' ? <InventarioPage tipoInicial='unidades' /> : active === 'bodegasInventario' ? <InventarioPage tipoInicial='bodegas' /> : active === 'cuentas' ? <CuentasPage /> : <main className="app-shell documento-operacion"><p>No tienes permisos de consulta asignados para esta empresa.</p></main>}
      </LimitePantalla>
    </div>
    </div>
    {sesion.empresaId && <VentanaChat key={sesion.usuarioId+sesion.empresaId} estado={estadoChat} cambiar={setEstadoChat}/>}
    <KenseiCargando visible={trabajando}/>
  </div>
}

