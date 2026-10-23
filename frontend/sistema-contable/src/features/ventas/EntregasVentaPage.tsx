import AccionesReporte from '../../components/AccionesReporte'
import {nuevoId} from '../../utils/identificadores'
import LogoReporte from '../../components/LogoReporte'
import { sinCerosDecimales } from '../../utils/numeros'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
import { leerVentas } from './importesVenta'
import { enviarEntrega, cantidadesIniciales } from './cantidadesEntrega'
import './documentosVenta.css'
type Opcion = { id: string; numero: string; cliente: string; codigoCliente: string }
type Bodega = { id: string; codigo: string; nombre: string }
type Opciones = { fecha: string; ordenes: Opcion[]; bodegas: Bodega[] }
type Linea = { lineaOrden: number; articuloId: string; codigo: string; nombre: string; unidad: string; cantidad: string; entregada: string; pendiente: string; existencia: string; activo: boolean; permiteDecimales: boolean }
type Datos = { registradoPor?: string | null; empresa: string; nitEmpresa: string | null; cliente: string; codigoCliente: string; direccionEntrega: string | null }
type Consulta = { id: string; numero: string; version: string; datos: Datos; bodega: string; lineas: Linea[] }
type Entrega = { id: string; numero: string; ordenNumero: string; bodegaNombre: string; fecha: string; usuario: string; observaciones: string | null; datos: Datos; lineas: { lineaOrden: number; cantidad: string; codigo: string; articulo: string; unidad: string }[] }
const fechaTexto = (s: string) => s.split('-').reverse().join('/')
export default function EntregasVentaPage() {
 const base = `/api/empresas/${obtenerSesion()?.empresaId}/entregas-venta`
 const [opciones, setOpciones] = useState<Opciones | null>(null), [historial, setHistorial] = useState<Entrega[]>([])
 const [orden, setOrden] = useState(''), [bodega, setBodega] = useState(''), [consulta, setConsulta] = useState<Consulta | null>(null)
 const [cantidades, setCantidades] = useState<Record<number, string>>({}), [observaciones, setObservaciones] = useState(''), [solicitud, setSolicitud] = useState(() => nuevoId())
 const [detalle, setDetalle] = useState<Entrega | null>(null), [busy, setBusy] = useState(false), [error, setError] = useState(''), [aviso, setAviso] = useState(''), [refresh, setRefresh] = useState(0)
 useEffect(() => { const c = new AbortController(); Promise.all([request<Opciones>(base + '/opciones', { signal: c.signal }), request<Entrega[]>(base, { signal: c.signal }, leerVentas<Entrega[]>)]).then(([o, h]) => { if (!c.signal.aborted) { setOpciones(o); setHistorial(h) } }).catch(e => { if (!c.signal.aborted) setError(e.message) }); return () => c.abort() }, [base, refresh])
 function limpiar() { setConsulta(null); setCantidades({}); setSolicitud(nuevoId()); setError(''); setAviso('') }
 async function consultar() {
  if (busy || !orden || !bodega) return
  setBusy(true); setError(''); setConsulta(null); setDetalle(null); setAviso('')
  try { const d = await request<Consulta>(`${base}/orden/${orden}?bodegaId=${bodega}`, {}, leerVentas<Consulta>); setConsulta(d); setCantidades(cantidadesIniciales(d.lineas)); setSolicitud(nuevoId()) } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo consultar.') } finally { setBusy(false) }
 }
 async function guardar() {
  if (!consulta || busy) return
  setBusy(true); setError(''); setAviso('')
  try {
   const lineas = consulta.lineas.map(l => ({ ...l, entregar: cantidades[l.lineaOrden] ?? '0' }))
   const body = enviarEntrega({ ordenId: consulta.id, bodegaId: bodega, versionOrden: consulta.version, solicitudId: solicitud, observaciones, lineas })
   const e = await request<Entrega>(base, { method: 'POST', body }, leerVentas<Entrega>); setDetalle(e); setConsulta(null); setOrden(''); setObservaciones(''); setSolicitud(nuevoId()); setRefresh(x => x + 1); setAviso(`${e.numero} registrada. Se descontaron las cantidades de la bodega seleccionada.`)
  } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo registrar. Consulta nuevamente las existencias.') } finally { setBusy(false) }
 }
 const puedeGuardar = puede('inventario.movimientos.crear') && puede('ventas.ordenes.ver')
 return <main className="app-shell documento-operacion documentos-venta"><header className="topbar"><div><p className="eyebrow">Ventas</p><h1>Entregas de ventas</h1><p>Selecciona la orden registrada y la bodega de salida. La cantidad se toma de la orden y no se puede modificar.</p></div></header>
 {error && <p className="message error" role="alert">{error}</p>}{aviso && <p className="message" role="status">{aviso}</p>}
 <ModalFormulario titulo="Consultar orden y bodega" inicialmenteAbierto={false}><section className="empresa-list"><h2>Consultar orden y bodega</h2><fieldset disabled={busy}><div className="form-grid">
 <label>Orden de venta<select value={orden} onChange={e => { limpiar(); setOrden(e.target.value) }}><option value="">Seleccionar orden</option>{opciones?.ordenes.map(o => <option key={o.id} value={o.id}>{o.numero} · {o.codigoCliente} · {o.cliente}</option>)}</select></label>
 <label>Bodega de salida<select value={bodega} onChange={e => { limpiar(); setBodega(e.target.value) }}><option value="">Seleccionar bodega</option>{opciones?.bodegas.map(b => <option key={b.id} value={b.id}>{b.codigo} · {b.nombre}</option>)}</select></label>
 </div><button disabled={!orden || !bodega || !opciones} onClick={() => void consultar()}>{busy ? 'Consultando…' : 'Consultar existencias y pendientes'}</button><button onClick={() => { limpiar(); setRefresh(x => x + 1) }}>Actualizar opciones</button></fieldset>
 {opciones && opciones.ordenes.length === 0 && <p>No hay órdenes registradas con cantidades pendientes de entrega.</p>}
 </section></ModalFormulario>
 {consulta && <ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={true}><section className="empresa-list"><h2>{consulta.numero} · {consulta.datos.cliente}</h2><p>Bodega: {consulta.bodega} · Fecha de entrega: {fechaTexto(opciones?.fecha ?? '')}</p><p>El saldo mostrado es la existencia física actual. Las órdenes todavía no reservan inventario; se vuelve a comprobar al guardar.</p><fieldset disabled={busy}><div className="table-wrap"><table><thead><tr><th>Artículo</th><th>Unidad</th><th>Ordenada</th><th>Entregada</th><th>Pendiente</th><th>Existencia</th><th>A entregar</th></tr></thead><tbody>{consulta.lineas.map(l => <tr key={l.lineaOrden}><td>{l.codigo} · {l.nombre}{!l.activo && <small> · Inactivo o no disponible para venta</small>}</td><td>{l.unidad}</td><td>{sinCerosDecimales(l.cantidad)}</td><td>{sinCerosDecimales(l.entregada)}</td><td>{sinCerosDecimales(l.pendiente)}</td><td>{sinCerosDecimales(l.existencia)}</td><td><span>{cantidades[l.lineaOrden] ?? l.pendiente}</span></td></tr>)}</tbody></table></div>
 <p>Se entregará toda la cantidad pendiente de la orden. Si no hay existencia suficiente, revisa los movimientos o traslada existencias a esta bodega.</p><label>Observaciones<textarea maxLength={500} value={observaciones} onChange={e => { setObservaciones(e.target.value); setSolicitud(nuevoId()) }}/></label>
 <p>Guardar registra la entrega y su salida de inventario. Si está activa la integración contable, también registra el costo de la salida.</p>{puedeGuardar && <button onClick={() => void guardar()}>{busy ? 'Registrando…' : 'Guardar entrega'}</button>}</fieldset></section></ModalFormulario>}
 <section className="empresa-list"><h2>Historial de entregas</h2><button disabled={busy} onClick={() => setRefresh(x => x + 1)}>Actualizar lista</button><div className="table-wrap"><table><thead><tr><th>Entrega</th><th>Fecha</th><th>Orden</th><th>Cliente</th><th>Bodega</th><th>Acción</th></tr></thead><tbody>{historial.map(e => <tr key={e.id}><td>{e.numero}</td><td>{fechaTexto(e.fecha)}</td><td>{e.ordenNumero}</td><td>{e.datos.cliente}</td><td>{e.bodegaNombre}</td><td><button disabled={busy} onClick={() => { setDetalle(e); setConsulta(null) }}>Abrir</button></td></tr>)}</tbody></table></div>{historial.length === 0 && <p>Todavía no hay entregas registradas.</p>}</section>
 {detalle && <section className="empresa-list"><AccionesReporte ruta={`/api/empresas/${obtenerSesion()!.empresaId}/reportes/EntregaVenta?id=${detalle.id}`} titulo="Entrega de venta"/><div className="reporte-imprimible documento-comercial"><LogoReporte/><h2>{detalle.datos.empresa}</h2><p>NIT {detalle.datos.nitEmpresa ?? '—'}</p><h3>Entrega {detalle.numero} · Registrada</h3><p>Fecha {fechaTexto(detalle.fecha)} · Orden {detalle.ordenNumero}</p><p>{detalle.datos.codigoCliente} · {detalle.datos.cliente}</p><p>Dirección de entrega: {detalle.datos.direccionEntrega ?? '—'}</p><p>Bodega de salida: {detalle.bodegaNombre}</p><table><thead><tr><th>Artículo</th><th>Unidad</th><th>Cantidad entregada</th></tr></thead><tbody>{detalle.lineas.map(l => <tr key={l.lineaOrden}><td>{l.codigo} · {l.articulo}</td><td>{l.unidad}</td><td>{sinCerosDecimales(l.cantidad)}</td></tr>)}</tbody></table>{detalle.observaciones && <p>{detalle.observaciones}</p>}<p>Vendedor / Usuario: {detalle.datos.registradoPor ?? detalle.usuario}</p><p>Recibido por: ____________________ Firma: ____________________</p><p>Documento de entrega. No es factura ni DTE FEL.</p></div></section>}
 </main>
}
