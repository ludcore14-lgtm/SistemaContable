import { sinCerosDecimales } from '../../utils/numeros'
import ModalOperacion from '../../components/ModalOperacion'
import '../../components/documentosOperacion.css'
import { useEffect, useState } from 'react'
import { empresasApi } from '../../api/empresas'
import type { Empresa } from '../../api/empresas'
import { asientosApi } from '../../api/asientos'
import type { Asiento } from '../../api/asientos'
import { cuentasApi } from '../../api/cuentas'
import type { Cuenta } from '../cuentas/types'
import { centavos, importe, totales } from './importes'
import './asientos.css'
import NuevoAsiento from './NuevoAsiento'

const hoyGuatemala = () => new Intl.DateTimeFormat('sv-SE', { timeZone: 'America/Guatemala' }).format(new Date())
const fecha = (value: string) => value.split('-').reverse().join('/')
const fechaHora = (value: string | null) => value ? new Date(value).toLocaleString('es-GT') : '—'
const estado = (row: Asiento) => <span className={`asiento-status ${row.anulado ? 'anulado' : ''}`}>{row.anulado ? 'Anulado' : 'Vigente'}</span>

export default function AsientosPage() {
  const [empresas, setEmpresas] = useState<Empresa[]>([])
  const [empresaId, setEmpresaId] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    empresasApi.listar(controller.signal).then(data => {
      if (controller.signal.aborted) return
      setEmpresas(data); setEmpresaId(data[0]?.id ?? '')
    }).catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [attempt])
  return <main className="app-shell documento-operacion">
    <header className="topbar"><div><p className="eyebrow">Contabilidad / Consultas</p><h1>Asientos contables</h1><p className="subtitle">Consulta movimientos, importes y datos de auditoría.</p></div></header>
    {error ? <div role="alert" className="message error">{error} <button onClick={() => { setError(''); setLoading(true); setAttempt(attempt + 1) }}>Reintentar</button></div>
      : loading ? <p role="status">Cargando empresas…</p>
      : empresas.length === 0 ? <p className="empty-state">Registra una empresa en la sección Empresas para comenzar.</p>
      : <><label className="company-select">Empresa<select value={empresaId} onChange={e => setEmpresaId(e.target.value)}>{empresas.map(e => <option key={e.id} value={e.id}>{e.nombre}{e.activa ? '' : ' (inactiva)'}</option>)}</select></label>
        <AsientosWorkspace key={empresaId} empresaId={empresaId} activa={empresas.find(e => e.id === empresaId)?.activa ?? false} /></>}
  </main>
}

function AsientosWorkspace({ empresaId, activa }: { empresaId: string; activa: boolean }) {
  const [creating, setCreating] = useState(false)
  const [success, setSuccess] = useState('')
  const [rows, setRows] = useState<Asiento[]>([])
  const [cuentas, setCuentas] = useState<Cuenta[]>([])
  const [cuentasError, setCuentasError] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  const [selected, setSelected] = useState<string | null>(null)
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('todos')
  const [desde, setDesde] = useState(hoyGuatemala)
  const [hasta, setHasta] = useState(hoyGuatemala)
  useEffect(() => {
    const controller = new AbortController()
    asientosApi.listar(empresaId, controller.signal).then(data => {
      if (!controller.signal.aborted) setRows(data)
    }).catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    cuentasApi.listar(empresaId, controller.signal).then(data => {
      if (!controller.signal.aborted) setCuentas(data)
    }).catch(() => { if (!controller.signal.aborted) setCuentasError('No se pudieron cargar los nombres de las cuentas. Se muestran sus identificadores.') })
    return () => controller.abort()
  }, [empresaId, attempt])
  const refresh = () => { setLoading(true); setError(''); setCuentasError(''); setSelected(null); setAttempt(attempt + 1) }
  const invalidDates = Boolean(desde && hasta && desde > hasta)
  const filtered = rows.filter(row => !invalidDates && (status === 'todos' || row.anulado === (status === 'anulados')) &&
    (!desde || row.fecha >= desde) && (!hasta || row.fecha <= hasta) &&
    `${row.numero} ${row.concepto} ${row.documentoReferencia ?? ''}`.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase())).sort((a,b)=>b.numero-a.numero || b.fecha.localeCompare(a.fecha))
  return <>
    {success && <p role="status" className="message success">{success}</p>}
    {creating && <NuevoAsiento empresaId={empresaId} onClose={() => setCreating(false)} onSaved={row => {
      setCreating(false); setRows(old => [row, ...old].sort((a, b) => b.fecha.localeCompare(a.fecha) || b.numero - a.numero));
      setSelected(row.id); setSearch(''); setStatus('todos'); setDesde(row.fecha); setHasta(row.fecha); setSuccess(`Asiento #${row.numero} guardado correctamente.`)
      setError(''); setAttempt(old => old + 1)
    }} />}
    <section className="empresa-list" aria-label="Listado de asientos">
      <div className="list-heading"><h2>Asientos de la empresa</h2><div className="actions"><button onClick={refresh} disabled={loading}>Actualizar</button><button className="primary-button" disabled={!activa || loading || Boolean(error)} onClick={() => { setSuccess(''); setCreating(true) }}>Nuevo asiento</button></div></div>
      {!activa && <p className="form-help">La empresa está inactiva; solo se permite consultar asientos.</p>}
      <div className="account-toolbar asiento-filters">
        <label>Buscar<input value={search} onChange={e => setSearch(e.target.value)} placeholder="Número, concepto o referencia" /></label>
        <label>Estado<select value={status} onChange={e => setStatus(e.target.value)}><option value="todos">Todos</option><option value="vigentes">Vigentes</option><option value="anulados">Anulados</option></select></label>
        <label>Desde<input type="date" value={desde} onChange={e => setDesde(e.target.value)} /></label>
        <label>Hasta<input type="date" value={hasta} onChange={e => setHasta(e.target.value)} /></label>
        <button onClick={() => { setSearch(''); setStatus('todos'); setDesde(hoyGuatemala()); setHasta(hoyGuatemala()) }}>Limpiar filtros</button>
      </div>
      {invalidDates && <p className="message error" role="alert">La fecha inicial no puede ser posterior a la final.</p>}
      {loading ? <p role="status" className="empty-state">Cargando asientos…</p> : error ? <div className="message error" role="alert">{error} <button onClick={refresh}>Reintentar</button></div>
        : <><p className="asiento-count" role="status">{filtered.length} de {rows.length} asientos · Número descendente. Los anulados se muestran para consulta histórica.</p>
          {filtered.length === 0 ? <p className="empty-state">{rows.length ? 'No hay asientos que coincidan con los filtros.' : 'Esta empresa todavía no tiene asientos registrados.'}</p>
            : <div className="table-wrap"><table><caption className="sr-only">Asientos contables con totales por asiento</caption><thead><tr><th>Número</th><th>Fecha</th><th>Concepto</th><th>Estado</th><th className="money">Debe GTQ</th><th className="money">Haber GTQ</th><th>Detalle</th></tr></thead>
              <tbody>{filtered.map(row => { const sum = totales(row.detalles); return <tr key={row.id} className={selected === row.id ? 'selected-asiento' : ''}>
                <td>#{row.numero}</td><td className="nowrap">{fecha(row.fecha)}</td><td className="asiento-concepto">{row.concepto}</td><td>{estado(row)}</td><td className="money">{importe(sum.debe)}</td><td className="money">{importe(sum.haber)}</td>
                <td><button aria-label={`Ver detalle del asiento ${row.numero}`} aria-expanded={selected === row.id} onClick={() => setSelected(row.id)}>Ver detalle</button></td>
              </tr> })}</tbody></table></div>}</>}
    </section>
    {selected && <ModalOperacion titulo={`Asiento #${rows.find(r=>r.id===selected)?.numero ?? "—"}`} cerrar={()=>setSelected(null)}><Detalle key={`${selected}-${attempt}`} empresaId={empresaId} id={selected} cuentas={cuentas} cuentasError={cuentasError} close={() => setSelected(null)} /></ModalOperacion>}
  </>
}

function Detalle({ empresaId, id, cuentas, cuentasError, close }: { empresaId: string; id: string; cuentas: Cuenta[]; cuentasError: string; close: () => void }) {
  const [row, setRow] = useState<Asiento | null>(null)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    asientosApi.obtener(empresaId, id, controller.signal).then(data => { if (!controller.signal.aborted) setRow(data) })
      .catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
    return () => controller.abort()
  }, [empresaId, id, attempt])
  const sum = row ? totales(row.detalles) : null
  return <section className="empresa-list asiento-detail" aria-label="Detalle del asiento">
    <div className="list-heading"><h2>{row ? `Asiento #${row.numero}` : 'Detalle del asiento'}</h2><button onClick={close}>Cerrar detalle</button></div>
    {error ? <div role="alert" className="message error">{error} <button onClick={() => { setError(''); setAttempt(attempt + 1) }}>Reintentar</button></div> : !row || !sum ? <p role="status">Cargando detalle…</p> : <>
      <p className="asiento-detail-concepto">{row.concepto}</p>
      <p>Moneda original: {row.moneda} · Tasa GTQ por unidad: {sinCerosDecimales(row.tipoCambio)} · Fecha: {row.fechaTipoCambio ?? row.fecha} · Fuente: {row.fuenteTipoCambio}.</p>
      {row.moneda === 'USD' && <details><summary>Importes originales en USD</summary><div className="table-wrap"><table><thead><tr><th>Línea</th><th>Debe USD</th><th>Haber USD</th></tr></thead><tbody>{row.detalles.map(d => <tr key={d.id}><td>{d.linea}</td><td>{importe(centavos(d.debeOriginal))}</td><td>{importe(centavos(d.haberOriginal))}</td></tr>)}</tbody></table></div></details>}
      <dl className="asiento-metadata"><div><dt>Fecha</dt><dd>{fecha(row.fecha)}</dd></div><div><dt>Estado</dt><dd>{estado(row)}</dd></div><div><dt>Tipo de documento</dt><dd>{row.tipoDocumento || '—'}</dd></div><div><dt>Referencia</dt><dd>{row.documentoReferencia || '—'}</dd></div></dl>
      {row.anulado && <div className="anulacion-info"><strong>Asiento anulado</strong><p>{row.motivoAnulacion || 'Sin motivo registrado'}</p><span>Por {row.anuladoPor || 'Sin usuario registrado'} · {fechaHora(row.fechaAnulacionUtc)}</span></div>}
      {cuentasError && <p role="status" className="message">{cuentasError}</p>}
      <div className="table-wrap"><table><caption className="sr-only">Líneas del asiento {row.numero}</caption><thead><tr><th>Línea</th><th>Cuenta</th><th>Descripción</th><th className="money">Debe GTQ</th><th className="money">Haber GTQ</th></tr></thead>
        <tbody>{[...row.detalles].sort((a, b) => a.linea - b.linea).map(detail => { const cuenta = cuentas.find(c => c.id === detail.cuentaContableId); return <tr key={detail.id}><td>{detail.linea}</td><td>{cuenta ? `${cuenta.codigo} — ${cuenta.nombre}` : detail.cuentaContableId}</td><td>{detail.descripcion || '—'}</td><td className="money">{importe(centavos(detail.debe))}</td><td className="money">{importe(centavos(detail.haber))}</td></tr> })}</tbody>
        <tfoot><tr><th colSpan={3}>Totales del asiento{row.anulado ? ' (anulado)' : ''}</th><td className="money">{importe(sum.debe)}</td><td className="money">{importe(sum.haber)}</td></tr></tfoot></table></div>
      <p className={`asiento-balance ${sum.debe === sum.haber ? '' : 'unbalanced'}`}>{sum.debe === sum.haber ? 'Asiento cuadrado' : `Diferencia Debe − Haber: ${importe(sum.debe - sum.haber)}`}</p>
      <h3>Auditoría</h3><dl className="asiento-metadata"><div><dt>Creado por</dt><dd>{row.createdBy || 'Sin usuario registrado'}</dd></div><div><dt>Creación</dt><dd>{fechaHora(row.createdAtUtc)}</dd></div><div><dt>Última modificación</dt><dd>{fechaHora(row.updatedAtUtc)}</dd></div></dl>
    </>}
  </section>
}
