import { useState } from 'react'
export type Pagina = 'notasCredito' | 'estadoProveedor' | 'pagosProveedor' | 'facturasCompra' | 'proveedores' | 'inicio' | 'cuentas' | 'empresas' | 'asientos' | 'libros' | 'inventario' | 'movimientos' | 'ajustes' | 'kardex' | 'valoracion' | 'integracion' | 'usuarios' | 'roles'
export type OpcionMenu = { id: Pagina; label: string }
const grupos: { nombre: string; paginas: Pagina[] }[] = [
  { nombre: 'Principal', paginas: ['inicio'] },
  { nombre: 'Compras', paginas: ['proveedores', 'facturasCompra', 'pagosProveedor', 'notasCredito', 'estadoProveedor'] },
  { nombre: 'Contabilidad', paginas: ['cuentas', 'asientos', 'libros'] },
  { nombre: 'Inventarios', paginas: ['inventario', 'movimientos', 'ajustes', 'kardex', 'valoracion', 'integracion'] },
  { nombre: 'Administración', paginas: ['empresas', 'usuarios', 'roles'] },
]
export default function MenuLateral({ opciones, activa, navegar, usuario, salir }: { opciones: OpcionMenu[]; activa?: Pagina; navegar: (p: Pagina) => void; usuario: string; salir: () => void }) {
  const [abiertos, setAbiertos] = useState<Record<string, boolean>>({})
  return <aside className="sidebar"><div className="sidebar-brand"><span className="brand-mark" aria-hidden="true">SC</span><div><strong>SistemaContable</strong><small>Gestión empresarial</small></div></div>
    <nav aria-label="Navegación principal">{grupos.map(g => { const items = g.paginas.flatMap(id => opciones.filter(x => x.id === id)); if (!items.length) return null; return <section className="nav-group" key={g.nombre}><button className="nav-group-toggle" aria-expanded={!!abiertos[g.nombre]} aria-controls={`menu-${g.nombre}`} onClick={() => setAbiertos(s => ({ ...s, [g.nombre]: !s[g.nombre] }))}>{g.nombre}<span aria-hidden="true">{abiertos[g.nombre] ? '−' : '+'}</span></button><div id={`menu-${g.nombre}`} hidden={!abiertos[g.nombre]}>{items.map(x => <button key={x.id} className="nav-item" aria-current={activa === x.id ? 'page' : undefined} onClick={() => { if (x.id === 'inicio') setAbiertos({}); navegar(x.id) }}>{x.label}</button>)}</div></section> })}</nav>
    <div className="sidebar-account"><small>Sesión iniciada</small><strong>{usuario}</strong><button onClick={salir}>Cerrar sesión</button></div>
  </aside>
}

