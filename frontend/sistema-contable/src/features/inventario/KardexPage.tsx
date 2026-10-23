import AccionesReporte from '../../components/AccionesReporte'
import { sinCerosDecimales } from '../../utils/numeros'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion } from '../../api/sesion'
import type { Opciones } from './MovimientosPage'

type Kardex = {
  articulo: { codigo: string; nombre: string; unidad: string }; bodega: string; desde: string; hasta: string
  saldoInicial: number; entradas: number; salidas: number; saldoFinal: number; existenciaActual: number
  saldoSegunHistorial: number; diferencia: number; conciliado: boolean; total: number; pagina: number; tamanoPagina: number
  items: { id: string; numero: number; fecha: string; tipo: string; esAjuste: boolean; origen: string | null; destino: string | null; entrada: number; salida: number; saldo: number; motivo: string; referencia: string; usuario: string }[]
}
const numero = (n: number) => n.toLocaleString('es-GT', { minimumFractionDigits: 0, maximumFractionDigits: 4 })
const hoy = () => new Intl.DateTimeFormat('sv-SE', { timeZone: 'America/Guatemala' }).format(new Date())
export default function KardexPage() {
  const empresa = obtenerSesion()?.empresaId
  const base = `/api/empresas/${empresa}/inventario-movimientos`
  const [opciones, setOpciones] = useState<Opciones>({ articulos: [], bodegas: [] })
  const [articulo, setArticulo] = useState(''); const [bodega, setBodega] = useState('')
  const [desde, setDesde] = useState(() => hoy().slice(0, 8) + '01'); const [hasta, setHasta] = useState(hoy)
  const [consulta, setConsulta] = useState<{ articuloId: string; bodegaId: string; desde: string; hasta: string; pagina: number; version: number } | null>(null)
  const [datos, setDatos] = useState<Kardex | null>(null); const [error, setError] = useState(''); const [busy, setBusy] = useState(false)
  const [errorOpciones, setErrorOpciones] = useState(''); const [versionOpciones, setVersionOpciones] = useState(0)
  useEffect(() => {
    const c = new AbortController()
    request<Opciones>(`${base}/opciones`, { signal: c.signal }).then(o => { if (!c.signal.aborted) { setOpciones(o); setErrorOpciones('') } }).catch(e => { if (!c.signal.aborted) setErrorOpciones(e instanceof Error ? e.message : 'No se pudieron cargar las opciones.') })
    return () => c.abort()
  }, [base, versionOpciones])
  useEffect(() => {
    if (!consulta) return
    const c = new AbortController()
    const filtros = new URLSearchParams({ articuloId: consulta.articuloId, desde: consulta.desde, hasta: consulta.hasta, pagina: String(consulta.pagina) })
    if (consulta.bodegaId) filtros.set('bodegaId', consulta.bodegaId)
    request<Kardex>(`${base}/kardex?${filtros}`, { signal: c.signal }).then(d => { if (!c.signal.aborted) { setDatos(d); setError('') } }).catch(e => { if (!c.signal.aborted) { setDatos(null); setError(e instanceof Error ? e.message : 'No se pudo consultar el Kardex.') } }).finally(() => { if (!c.signal.aborted) setBusy(false) })
    return () => c.abort()
  }, [base, consulta])
  const pagina = (n: number) => { setBusy(true); setConsulta(c => c && ({ ...c, pagina: n })) }
  return <main className="app-shell documento-operacion movements-page">
    <header className="topbar"><div><p className="eyebrow">Inventarios</p><h1>Kardex por artículo</h1><p>Entradas, salidas y saldos en la unidad base del artículo.</p></div></header>
    {errorOpciones && <p role="alert" className="message error">{errorOpciones} <button onClick={() => setVersionOpciones(v => v + 1)}>Reintentar opciones</button></p>}
    {consulta&&datos&&<AccionesReporte disabled={busy} titulo="Kárdex de inventario" ruta={`/api/empresas/${empresa}/reportes/Kardex?${new URLSearchParams({articuloId:consulta.articuloId,desde:consulta.desde,hasta:consulta.hasta,...(consulta.bodegaId?{bodegaId:consulta.bodegaId}:{})})}`}/>}
    <ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={false}><form className="empresa-form" onSubmit={e => { e.preventDefault(); if (!articulo || !desde || !hasta || desde > hasta) { setError('Selecciona un artículo y un rango de fechas válido.'); return } setError(''); setBusy(true); setConsulta(c => ({ articuloId: articulo, bodegaId: bodega, desde, hasta, pagina: 1, version: (c?.version ?? 0) + 1 })) }}>
      <fieldset disabled={busy || !!errorOpciones}><div className="movement-filters">
        <label>Artículo<select required value={articulo} onChange={e => setArticulo(e.target.value)}><option value="">Selecciona un artículo</option>{opciones.articulos.map(a => <option key={a.id} value={a.id}>{a.codigo} · {a.nombre}{a.activo ? '' : ' (inactivo)'}</option>)}</select></label>
        <label>Bodega<select value={bodega} onChange={e => setBodega(e.target.value)}><option value="">Todas las bodegas</option>{opciones.bodegas.map(b => <option key={b.id} value={b.id}>{b.nombre}{b.activo ? '' : ' (inactiva)'}</option>)}</select></label>
        <label>Desde<input required type="date" value={desde} onChange={e => setDesde(e.target.value)} /></label>
        <label>Hasta<input required type="date" min={desde} value={hasta} onChange={e => setHasta(e.target.value)} /></label>
      </div><p className="form-help">Días completos y horarios de Guatemala. Todas las bodegas incluye los traslados como entrada y salida del mismo importe, sin cambiar el total.</p><button className="primary-button">{busy ? 'Consultando…' : 'Consultar Kardex'}</button></fieldset>
    </form></ModalFormulario>
    {error && <p className="message error" role="alert">{error}</p>}
    {busy ? <p role="status">Consultando movimientos…</p> : datos ? <section className="empresa-list">
      <h2>{datos.articulo.codigo} · {datos.articulo.nombre}</h2><p>{datos.bodega} · {datos.desde} a {datos.hasta} · {datos.articulo.unidad}</p>
      <div className="table-wrap"><table><thead><tr><th>Saldo inicial</th><th>Entradas del período</th><th>Salidas del período</th><th>Saldo final</th></tr></thead><tbody><tr>{[datos.saldoInicial, datos.entradas, datos.salidas, datos.saldoFinal].map((n, i) => <td key={i} className="quantity-cell">{numero(n)}</td>)}</tr></tbody></table></div>
      <p className={datos.conciliado ? 'message success' : 'message error'} role="status">{datos.conciliado ? 'Historial conciliado con existencias actuales.' : `Diferencia entre existencias e historial: ${numero(datos.diferencia)}. Revisa los saldos heredados o movimientos faltantes.`} Existencia actual: {numero(datos.existenciaActual)}. Saldo de todo el historial: {numero(datos.saldoSegunHistorial)}.</p>
      <p className="form-help">El saldo final corresponde al cierre del período; la conciliación incluye también los movimientos posteriores. El saldo inicial se calcula con el historial anterior al rango.</p>
      <div className="table-wrap"><table><thead><tr><th>Fecha / N.º</th><th>Operación / Bodegas</th><th>Entrada</th><th>Salida</th><th>Saldo</th><th>Auditoría</th></tr></thead><tbody>{datos.items.map(m => <tr key={m.id}><td>{new Date(m.fecha).toLocaleString('es-GT', { timeZone: 'America/Guatemala' })}<br />#{m.numero}</td><td>{m.esAjuste ? 'Ajuste · ' : ''}{m.tipo}<br />{m.origen ?? 'Exterior'} → {m.destino ?? 'Exterior'}</td><td className="quantity-cell">{numero(m.entrada)}</td><td className="quantity-cell">{numero(m.salida)}</td><td className="quantity-cell">{numero(m.saldo)}</td><td>{m.motivo}<br />{m.referencia && <>Referencia: {m.referencia}<br /></>}Usuario: {m.usuario}</td></tr>)}</tbody></table></div>
      {!datos.items.length && <p className="empty-state">No hay movimientos en esta página del período seleccionado.</p>}
      <div className="movement-pagination"><button disabled={datos.pagina <= 1} onClick={() => pagina(datos.pagina - 1)}>Anterior</button><span>{sinCerosDecimales(datos.total)} movimientos · Página {datos.pagina} de {Math.max(1, Math.ceil(datos.total / datos.tamanoPagina))}</span><button disabled={datos.pagina * datos.tamanoPagina >= datos.total} onClick={() => pagina(datos.pagina + 1)}>Siguiente</button></div>
    </section> : <p className="empty-state">Selecciona el artículo y consulta su Kardex.</p>}
  </main>
}
