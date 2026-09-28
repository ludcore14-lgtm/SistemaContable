import { useEffect, useState } from 'react'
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
import { guardarSesion, obtenerSesion, puede } from './api/sesion'
import './App.css'

type Page = Pagina
export default function App() {
  const [sesion, setSesion] = useState(obtenerSesion)
  const [page, setPage] = useState<Page>('inicio')
  const [menuAbierto, setMenuAbierto] = useState(true)
  useEffect(() => { const update = () => { setSesion(obtenerSesion()); setPage('inicio') }; window.addEventListener('sesion-cambio', update); return () => window.removeEventListener('sesion-cambio', update) }, [])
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
  if (!sesion) return <LoginPage />
  const available = ([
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
    { id: 'inventario', label: 'Catálogos', visible: puede('inventario.catalogo.ver') },
    { id: 'usuarios', label: 'Usuarios', visible: sesion.esSuperUsuario },
    { id: 'roles', label: 'Roles y permisos', visible: sesion.esSuperUsuario },
  ] satisfies { id: Page; label: string; visible: boolean }[]).filter(x => x.visible)
  const active = available.some(x => x.id === page) ? page : available[0]?.id
  return <div className={`application-layout ${menuAbierto ? '' : 'menu-closed'}`}>
    {menuAbierto && <MenuLateral opciones={available} activa={active} navegar={setPage} usuario={sesion.nombreUsuario} salir={() => guardarSesion(null)} />}
    <div className="application-content"><header className="application-header"><button aria-label={menuAbierto ? 'Ocultar menú' : 'Mostrar menú'} aria-expanded={menuAbierto} onClick={() => setMenuAbierto(v => !v)}>☰ Menú</button><p>{(active === 'notasCredito' || active === 'estadoProveedor' || active === 'proveedores' || active === 'facturasCompra' || active === 'pagosProveedor') ? 'Compras' : active === 'inicio' ? 'SistemaContable' : active === 'usuarios' || active === 'roles' || active === 'empresas' ? 'Administración' : (active === 'inventario' || active === 'movimientos' || active === 'ajustes' || active === 'kardex' || active === 'valoracion' || active === 'integracion') ? 'Inventarios' : 'Contabilidad'} <span aria-hidden="true">/</span> <strong>{available.find(x => x.id === active)?.label ?? 'Inicio'}</strong></p></header>
    <div className="session-company"><span>Empresa activa</span><strong>{sesion.empresas.find(x => x.id === sesion.empresaId)?.nombre ?? 'Sin empresa seleccionada'}</strong><small>Para cambiar de empresa, cierra sesión e ingresa nuevamente.</small></div>
    <div key={`${sesion.usuarioId}-${sesion.empresaId ?? ''}`}>
      {active === 'inicio' ? <main className="app-shell welcome-screen"><h1>Bienvenido, {sesion.nombre}</h1></main> : active === 'usuarios' || active === 'roles' ? <AdministracionPage key={active} vista={active} /> : active === 'empresas' ? <EmpresasPage /> : !sesion.empresaId ? <main className="app-shell"><h1>Bienvenido, {sesion.nombre}</h1><p>{sesion.empresas.length ? 'Selecciona una empresa para trabajar.' : 'Todavía no tienes empresas asignadas. Contacta al SuperUsuario.'}</p></main> : active === 'notasCredito' ? <NotasCreditoPage /> : active === 'estadoProveedor' ? <EstadoProveedorPage /> : active === 'pagosProveedor' ? <PagosProveedorPage /> : active === 'facturasCompra' ? <FacturasCompraPage /> : active === 'proveedores' ? <ProveedoresPage /> : active === 'asientos' ? <AsientosPage /> : active === 'libros' ? <LibrosPage /> : active === 'integracion' ? <ContabilidadInventarioPage /> : active === 'valoracion' ? <ValoracionPage /> : active === 'kardex' ? <KardexPage /> : active === 'ajustes' ? <MovimientosPage key="ajustes" ajustes /> : active === 'movimientos' ? <MovimientosPage key="movimientos" /> : active === 'inventario' ? <InventarioPage /> : active === 'cuentas' ? <CuentasPage /> : <main className="app-shell"><p>No tienes permisos de consulta asignados para esta empresa.</p></main>}
    </div>
    </div>
  </div>
}
