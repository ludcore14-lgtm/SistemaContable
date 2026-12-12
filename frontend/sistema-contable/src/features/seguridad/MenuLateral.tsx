import MarcaSistema from '../../components/MarcaSistema'
import { useState } from 'react'
import IconoModulo from '../../components/IconoModulo'
import SelectorTemaKensei from './SelectorTemaKensei'
export type Pagina = 'educacionCarreras' | 'educacion' | 'chat' | 'licencia' | 'rhPortal' | 'rhEmpleados' | 'rhOrganizacion' | 'rhContratos' | 'rhSolicitudes' | 'rhAsistencia' | 'rhExpediente' | 'rhReclutamiento' | 'rhDesarrollo' | 'rhNomina' | 'rhAuditoria' | 'reportesRh' | 'respaldos' | 'diagnostico' | 'reportesAgenda' | 'reportesClientes' | 'reportesVentas' | 'reportesCompras' | 'reportesProduccion' | 'reportesFel' | 'reportesContabilidad' | 'reportesInventarios' | 'reportesAdministracion' | 'reportesConsultas' | 'reporteVentas' | 'reporteCompras' | 'movil' | 'correo' | 'agenda' | 'consultas' | 'activosFijos' | 'tiposArticulo' | 'produccion' | 'liquidacionesTarjeta' | 'fel' | 'notasCreditoVenta' | 'anticiposCliente' | 'configuracionVentas' | 'cobrosVenta' | 'puntoVenta' | 'ventasPendientesPos' | 'despachoPos' | 'tiendaPedidos' | 'tiendaConfiguracion' | 'facturacionVenta' | 'entregasVenta' | 'cotizaciones' | 'ordenesVenta' | 'clientes' | 'conciliaciones' | 'anticiposProveedor' | 'notasCredito' | 'estadoProveedor' | 'pagosProveedor' | 'facturasCompra' | 'proveedores' | 'inicio' | 'cuentas' | 'empresas' | 'asientos' | 'libros' | 'inventario' | 'unidadesInventario' | 'bodegasInventario' | 'movimientos' | 'ajustes' | 'kardex' | 'valoracion' | 'integracion' | 'usuarios' | 'roles'
export type OpcionMenu = { id: Pagina; label: string }
const grupos: { nombre: string; paginas: Pagina[] }[] = [
  { nombre: 'Principal', paginas: ['inicio','chat','movil','agenda','reportesAgenda'] },
  { nombre: 'Educación', paginas: ['educacion','educacionCarreras'] },
  { nombre: 'Consultas', paginas: ['consultas','reportesConsultas'] },
  { nombre: 'Clientes / proveedores', paginas: ['clientes','proveedores','reportesClientes'] },
  { nombre: 'Ventas', paginas: ['puntoVenta','ventasPendientesPos','despachoPos','tiendaPedidos','tiendaConfiguracion','reporteVentas','reportesVentas', 'cotizaciones', 'ordenesVenta', 'facturacionVenta', 'anticiposCliente', 'cobrosVenta', 'liquidacionesTarjeta', 'notasCreditoVenta'] },
  { nombre: 'Compras', paginas: ['reporteCompras','reportesCompras','anticiposProveedor', 'facturasCompra', 'pagosProveedor', 'notasCredito', 'estadoProveedor'] },
  { nombre: 'Producción', paginas: ['produccion','reportesProduccion'] },
  { nombre: 'FEL', paginas: ['fel','reportesFel'] },
  { nombre: 'Contabilidad', paginas: ['activosFijos','reportesContabilidad', 'configuracionVentas', 'conciliaciones', 'cuentas', 'asientos', 'libros'] },
  { nombre: 'Inventarios', paginas: ['tiposArticulo','reportesInventarios', 'inventario', 'unidadesInventario', 'bodegasInventario', 'movimientos', 'ajustes', 'kardex', 'valoracion', 'integracion'] },
  { nombre: 'Recursos Humanos', paginas: ['rhPortal','rhEmpleados','rhOrganizacion','rhContratos','rhSolicitudes','rhAsistencia','rhExpediente','rhReclutamiento','rhDesarrollo','rhNomina','rhAuditoria','reportesRh'] },
  { nombre: 'Administración', paginas: ['licencia', 'empresas', 'usuarios','reportesAdministracion','respaldos','diagnostico', 'roles', 'correo'] },
]
export default function MenuLateral({ opciones, activa, navegar, usuario, salir }: { opciones: OpcionMenu[]; activa?: Pagina; navegar: (p: Pagina) => void; usuario: string; salir: () => void }) {
  const [abiertos, setAbiertos] = useState<Record<string, boolean>>({})
  return <aside className="sidebar"><div className="sidebar-brand"><MarcaSistema compacta/></div>
    <nav aria-label="Navegación principal">{grupos.map(g => { const items = g.paginas.flatMap(id => opciones.filter(x => x.id === id)); if (!items.length) return null; return <section className="nav-group" key={g.nombre}><button className="nav-group-toggle" aria-expanded={!!abiertos[g.nombre]} aria-controls={`menu-${g.nombre}`} onClick={() => setAbiertos(s => ({ ...s, [g.nombre]: !s[g.nombre] }))}><span className="nav-label"><IconoModulo grupo={g.nombre}/>{g.nombre}</span><span aria-hidden="true">{abiertos[g.nombre] ? '−' : '+'}</span></button><div id={`menu-${g.nombre}`} className={`nav-collapse ${abiertos[g.nombre]?'abierto':''}`} inert={!abiertos[g.nombre]}><div>{items.map(x => <button key={x.id} className="nav-item" aria-current={activa === x.id ? 'page' : undefined} onClick={() => { if (x.id === 'inicio') setAbiertos({}); navegar(x.id) }}><IconoModulo pagina={x.id}/>{x.label}</button>)}</div></div></section> })}</nav>
    <div className="sidebar-account"><small>Sesión iniciada</small><strong>{usuario}</strong><SelectorTemaKensei compacto/><div id="instalar-kensei-menu"/><button onClick={salir}>Cerrar sesión</button></div>
  </aside>
}

