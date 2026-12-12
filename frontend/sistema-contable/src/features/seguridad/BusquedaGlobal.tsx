import { useEffect, useMemo, useRef, useState } from 'react'
import type { OpcionMenu, Pagina } from './MenuLateral'
import './busquedaGlobal.css'

const grupos: Partial<Record<Pagina, string>> = {
  inicio:'Principal', chat:'Principal', movil:'Principal', agenda:'Principal', reportesAgenda:'Principal',
  educacion:'Educación', educacionCarreras:'Educación', consultas:'Consultas', reportesConsultas:'Consultas',
  clientes:'Clientes / proveedores', proveedores:'Clientes / proveedores', reportesClientes:'Clientes / proveedores',
  puntoVenta:'Ventas', ventasPendientesPos:'Ventas', despachoPos:'Ventas', tiendaPedidos:'Ventas', tiendaConfiguracion:'Ventas', reporteVentas:'Ventas', reportesVentas:'Ventas', cotizaciones:'Ventas', ordenesVenta:'Ventas', facturacionVenta:'Ventas', entregasVenta:'Ventas', anticiposCliente:'Ventas', cobrosVenta:'Ventas', liquidacionesTarjeta:'Ventas', notasCreditoVenta:'Ventas',
  reporteCompras:'Compras', reportesCompras:'Compras', anticiposProveedor:'Compras', facturasCompra:'Compras', pagosProveedor:'Compras', notasCredito:'Compras', estadoProveedor:'Compras',
  produccion:'Producción', reportesProduccion:'Producción', fel:'FEL', reportesFel:'FEL',
  activosFijos:'Contabilidad', reportesContabilidad:'Contabilidad', configuracionVentas:'Contabilidad', conciliaciones:'Contabilidad', cuentas:'Contabilidad', asientos:'Contabilidad', libros:'Contabilidad',
  tiposArticulo:'Inventarios', reportesInventarios:'Inventarios', inventario:'Inventarios', unidadesInventario:'Inventarios', bodegasInventario:'Inventarios', movimientos:'Inventarios', ajustes:'Inventarios', kardex:'Inventarios', valoracion:'Inventarios', integracion:'Inventarios',
  rhPortal:'Recursos Humanos', rhEmpleados:'Recursos Humanos', rhOrganizacion:'Recursos Humanos', rhContratos:'Recursos Humanos', rhSolicitudes:'Recursos Humanos', rhAsistencia:'Recursos Humanos', rhExpediente:'Recursos Humanos', rhReclutamiento:'Recursos Humanos', rhDesarrollo:'Recursos Humanos', rhNomina:'Recursos Humanos', rhAuditoria:'Recursos Humanos', reportesRh:'Recursos Humanos',
  licencia:'Administración', empresas:'Administración', usuarios:'Administración', reportesAdministracion:'Administración', respaldos:'Administración', diagnostico:'Administración', roles:'Administración', correo:'Administración',
}

const alias: Partial<Record<Pagina, string>> = {
  inicio:'inicio resumen panel principal',
  puntoVenta:'pos caja cajero caja registradora cobrar', ventasPendientesPos:'sincronizar pendientes sin conexión offline',
  despachoPos:'despacho despacho pos entregar entregas pedidos por entregar', tiendaPedidos:'tienda online tienda en línea carrito compras web pedidos', tiendaConfiguracion:'ofertas promociones descuentos integrar integración conector api tienda online',
  cotizaciones:'cotización cotizar propuesta', ordenesVenta:'orden pedido', facturacionVenta:'factura facturar', reporteVentas:'ventas resumen', reportesVentas:'ventas reportes',
  inventario:'artículos productos catalogo', tiposArticulo:'tipo categorías clasificacion', bodegasInventario:'bodega almacén almacenes', unidadesInventario:'unidades medida', movimientos:'movimientos entradas salidas traslados', ajustes:'ajustes existencias', kardex:'kardex existencias historial',
  clientes:'cliente', proveedores:'proveedor', consultas:'paciente medico clínica',
}

function normalizar(valor: string) { return valor.toLocaleLowerCase('es').normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim() }

export default function BusquedaGlobal({ opciones, navegar }: { opciones: OpcionMenu[]; navegar: (pagina: Pagina) => void }) {
  const [abierta, setAbierta] = useState(false)
  const [consulta, setConsulta] = useState('')
  const input = useRef<HTMLInputElement>(null)

  useEffect(() => {
    const atajo = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'b' && !e.altKey) {
        e.preventDefault(); setAbierta(true)
      } else if (e.key === 'Escape') setAbierta(false)
    }
    window.addEventListener('keydown', atajo)
    return () => window.removeEventListener('keydown', atajo)
  }, [])

  useEffect(() => { if (abierta) { setConsulta(''); requestAnimationFrame(() => input.current?.focus()) } }, [abierta])

  const resultados = useMemo(() => {
    const q = normalizar(consulta)
    if (!q) return []
    const puntuacion = (op: OpcionMenu) => {
      const label = normalizar(op.label), grupo = normalizar(grupos[op.id] ?? ''), ids = normalizar(op.id), synonyms = normalizar(alias[op.id] ?? '')
      if (label === q) return 5
      if (label.startsWith(q)) return 4
      if (label.includes(q)) return 3
      if (synonyms.split(' ').some(x => x.startsWith(q) && x.length > 2)) return 2
      if (grupo.includes(q) || synonyms.includes(q) || ids.includes(q)) return 1
      return 0
    }
    return opciones.map(op => ({ op, score: puntuacion(op) })).filter(x => x.score > 0).sort((a,b) => b.score-a.score || a.op.label.localeCompare(b.op.label,'es')).slice(0,10).map(x => x.op)
  }, [consulta, opciones])

  const irA = (pagina: Pagina) => { setAbierta(false); navegar(pagina) }

  return <>
    <button className="busqueda-global-abrir" type="button" aria-label="Buscar en Kensei (Ctrl+B)" onClick={() => setAbierta(true)}><span aria-hidden="true">⌕</span><span>Buscar en Kensei</span><kbd>Ctrl+B</kbd></button>
    {abierta && <div className="busqueda-global-fondo" role="presentation" onMouseDown={e => { if (e.target === e.currentTarget) setAbierta(false) }}>
      <section className="busqueda-global" role="dialog" aria-modal="true" aria-labelledby="busqueda-global-titulo">
        <h2 id="busqueda-global-titulo">¿A dónde quieres ir?</h2>
        <label><span className="sr-only">Buscar una opción</span><input ref={input} type="search" value={consulta} onChange={e => setConsulta(e.target.value)} placeholder="Escribe ventas, punto de venta, despacho…" onKeyDown={e => { if (e.key === 'Enter' && resultados[0]) irA(resultados[0].id) }}/></label>
        <p className="busqueda-global-ayuda">{consulta.trim() ? 'Elige un resultado o sigue escribiendo para afinar la búsqueda.' : 'Escribe el nombre de una opción para buscarla. Los accesos aparecerán aquí cuando empieces a escribir.'}</p>
        {consulta.trim() && <div className="busqueda-global-resultados" role="listbox" aria-label="Opciones de Kensei">
          {resultados.map(op => <button type="button" role="option" key={op.id} onClick={() => irA(op.id)}><span>{op.label}</span><small>{grupos[op.id] ?? 'Kensei'}</small><b aria-hidden="true">↵</b></button>)}
          {!resultados.length && <p>No encontré opciones que coincidan. Prueba con otra palabra.</p>}
        </div>}
        <footer><span>{resultados.length > 0 && <><kbd>Enter</kbd> abrir primera opción</>}</span><button type="button" onClick={() => setAbierta(false)}>Cerrar <kbd>Esc</kbd></button></footer>
      </section>
    </div>}
  </>
}
