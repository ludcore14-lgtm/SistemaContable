import { useEffect, useRef, useState } from 'react'
import { request } from '../../api/client'
import { cuentasApi } from '../../api/cuentas'
import { asientosApi } from '../../api/asientos'
import type { Asiento } from '../../api/asientos'
import type { Cuenta } from '../cuentas/types'
import MonedaAsientoFields from './MonedaAsientoFields'
import { conversionGTQ, balance, cuentasMovimiento, validar, validarLinea } from './crear'
import type { AsientoForm, LineaForm, Periodo } from './crear'
import { importe } from './importes'

const linea = (): LineaForm => ({ id: crypto.randomUUID(), cuentaContableId: '', descripcion: '', debe: '', haber: '' })
export default function NuevoAsiento({ empresaId, onClose, onSaved }: { empresaId: string; onClose: () => void; onSaved: (row: Asiento) => void }) {
  const dialog = useRef<HTMLDialogElement>(null)
  const submitting = useRef(false)
  const [fechaInicial] = useState(() => new Intl.DateTimeFormat('sv-SE', { timeZone: 'America/Guatemala' }).format(new Date()))
  const periodoInicial = useRef('')
  const [busquedas, setBusquedas] = useState<Record<string, string>>({})
  const [saving, setSaving] = useState(false)
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  const [periodos, setPeriodos] = useState<Periodo[]>([])
  const [cuentas, setCuentas] = useState<Cuenta[]>([])
  const [form, setForm] = useState<AsientoForm>(() => ({ moneda: 'GTQ', tipoCambio: '1', fuenteTipoCambio: 'Moneda base', fechaTipoCambio: fechaInicial, periodoContableId: '', fecha: fechaInicial, numero: '', concepto: '', tipoDocumento: '', documentoReferencia: '', createdBy: '', detalles: [linea(), linea()] }))
  useEffect(() => { const node = dialog.current; node?.showModal(); return () => node?.close() }, [])
  useEffect(() => {
    const controller = new AbortController()
    Promise.all([request<Periodo[]>(`/api/empresas/${encodeURIComponent(empresaId)}/periodos-contables`, { signal: controller.signal }), cuentasApi.listar(empresaId, controller.signal)])
      .then(([ps, cs]) => { if (!controller.signal.aborted) { setPeriodos(ps); setCuentas(cs); const actual = ps.find(p => !p.cerrado && p.fechaInicio <= fechaInicial && p.fechaFin >= fechaInicial); periodoInicial.current = actual?.id ?? ''; setForm(old => ({ ...old, periodoContableId: old.periodoContableId || periodoInicial.current })) } })
      .catch((e: Error) => { if (!controller.signal.aborted) setLoadError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [empresaId, attempt, fechaInicial])
  let baseGTQ: { debe: bigint; haber: bigint } | null = null
  try { baseGTQ = conversionGTQ(form) } catch { /* La validación explica el dato pendiente. */ }
  const disponibles = cuentasMovimiento(cuentas).sort((a, b) => a.codigo.localeCompare(b.codigo, 'es', { numeric: true }))
  const abiertos = periodos.filter(p => !p.cerrado)
  const periodo = abiertos.find(p => p.id === form.periodoContableId)
  const validation = validar(form, periodos, cuentas)
  let sum: { debe: bigint; haber: bigint } | null = null
  try { sum = balance(form.detalles) } catch { /* El mensaje de validación identifica la línea. */ }
  const setField = (key: keyof Omit<AsientoForm, 'detalles'>, value: string) => { setError(''); setForm(old => ({ ...old, [key]: value, ...(key === 'fecha' ? { fechaTipoCambio: value, ...(old.moneda === 'USD' ? { tipoCambio: '', fuenteTipoCambio: 'Documento' } : {}) } : {}) })) }
  const changeLine = (id: string, key: keyof LineaForm, value: string) => {
    setError(''); setForm(old => ({ ...old, detalles: old.detalles.map(row => row.id === id ? { ...row, [key]: value } : row) }))
  }
  const close = () => {
    if (submitting.current) return
    const dirty = form.moneda === 'USD' || form.numero || form.concepto || form.fecha !== fechaInicial || form.periodoContableId !== periodoInicial.current || form.tipoDocumento || form.documentoReferencia || form.createdBy || form.detalles.some(row => row.cuentaContableId || row.descripcion || row.debe || row.haber)
    if (!dirty || window.confirm('¿Descartar este asiento sin guardar?')) onClose()
  }
  async function save(event: React.SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    if (validation) { setError(validation); return }
    submitting.current = true; setSaving(true); setError('')
    try { const result = await asientosApi.crear(empresaId, form); onSaved(result) }
    catch (e) { setError(`${(e as Error).message} Los datos permanecen en el formulario. Si hubo un corte de conexión, consulta el listado antes de volver a guardar.`) }
    finally { submitting.current = false; setSaving(false) }
  }
  return <dialog ref={dialog} className="nuevo-asiento-dialog" aria-labelledby="nuevo-asiento-title" onCancel={event => { event.preventDefault(); close() }}>
    <div className="list-heading"><div><p className="eyebrow">Registro contable</p><h2 id="nuevo-asiento-title">Nuevo asiento</h2></div><button type="button" disabled={saving} onClick={close}>Cancelar</button></div>
    {loading ? <p role="status">Cargando períodos y cuentas…</p> : loadError ? <div className="message error" role="alert">{loadError} <button onClick={() => { setLoadError(''); setLoading(true); setAttempt(attempt + 1) }}>Reintentar</button></div>
      : !abiertos.length ? <p className="empty-state">No hay períodos abiertos. Crea o reabre un período antes de registrar asientos.</p>
      : !disponibles.length ? <p className="empty-state">No hay cuentas activas de movimiento. Revisa el plan de cuentas.</p>
      : <form onSubmit={save} noValidate aria-busy={saving}>
        <fieldset disabled={saving} className="asiento-fields"><legend className="sr-only">Datos del nuevo asiento</legend>
          <div className="asiento-header-fields">
            <label>Período abierto<select required value={form.periodoContableId} onChange={e => setField('periodoContableId', e.target.value)}><option value="">Selecciona un período</option>{abiertos.map(p => <option key={p.id} value={p.id}>{String(p.mes).padStart(2, '0')}/{p.anio}</option>)}</select></label>
            <label>Fecha<input required type="date" min={periodo?.fechaInicio} max={periodo?.fechaFin} value={form.fecha} onChange={e => setField('fecha', e.target.value)} /></label>
            <label>Número de asiento<input required type="number" min="1" max="2147483647" step="1" value={form.numero} onChange={e => setField('numero', e.target.value)} /><small>Debe ser único en esta empresa.</small></label>
            <label>Concepto<input required maxLength={500} value={form.concepto} onChange={e => setField('concepto', e.target.value)} /></label>
            <label>Tipo de documento (opcional)<input maxLength={50} value={form.tipoDocumento} onChange={e => setField('tipoDocumento', e.target.value)} /></label>
            <label>Referencia (opcional)<input maxLength={100} value={form.documentoReferencia} onChange={e => setField('documentoReferencia', e.target.value)} /></label>
            <label>Registrado por (opcional)<input maxLength={100} value={form.createdBy} onChange={e => setField('createdBy', e.target.value)} /><small>Nombre informado por quien registra el asiento.</small></label>
          </div>
          <h3>Líneas del asiento</h3><p id="lineas-ayuda" className="form-help">Selecciona cuentas activas sin subcuentas. Usa punto o coma decimal, sin separadores de miles. Ingresa un importe en Debe o Haber, solo en uno. Debe haber al menos dos líneas.</p>
          <div className="table-wrap"><table><caption className="sr-only">Líneas del nuevo asiento</caption><thead><tr><th>Línea</th><th>Cuenta</th><th>Descripción</th><th>Debe</th><th>Haber</th><th>Acción</th></tr></thead><tbody>
            {form.detalles.map((row, index) => {
              const consulta = (busquedas[row.id] ?? '').trim().toLocaleLowerCase('es')
              const opciones = disponibles.filter(c => c.id === row.cuentaContableId || `${c.codigo} ${c.nombre}`.toLocaleLowerCase('es').includes(consulta))
              const problema = validarLinea(row, disponibles)
              return <tr key={row.id}><td>{index + 1}</td><td data-label="Cuenta"><input type="search" aria-label={`Buscar cuenta línea ${index + 1}`} placeholder="Buscar código o nombre" value={busquedas[row.id] ?? ''} onChange={e => setBusquedas(old => ({ ...old, [row.id]: e.target.value }))} />
                <select required aria-describedby={`error-${row.id}`} aria-invalid={!row.cuentaContableId} aria-label={`Cuenta línea ${index + 1}`} value={row.cuentaContableId} onChange={e => changeLine(row.id, 'cuentaContableId', e.target.value)}><option value="">Selecciona una cuenta</option>{opciones.map(c => <option key={c.id} value={c.id}>{c.codigo} — {c.nombre}</option>)}</select>{!opciones.length && <small role="status">No hay cuentas que coincidan.</small>}<small id={`error-${row.id}`} className="linea-error">{problema}</small></td><td data-label="Descripción"><input aria-label={`Descripción línea ${index + 1}`} maxLength={300} value={row.descripcion} onChange={e => changeLine(row.id, 'descripcion', e.target.value)} /></td>
              <td data-label="Debe"><input aria-describedby={`error-${row.id} lineas-ayuda`} aria-invalid={Boolean(problema)} aria-label={`Debe línea ${index + 1}`} inputMode="decimal" placeholder="0.00" value={row.debe} onChange={e => changeLine(row.id, 'debe', e.target.value)} /></td><td data-label="Haber"><input aria-describedby={`error-${row.id} lineas-ayuda`} aria-invalid={Boolean(problema)} aria-label={`Haber línea ${index + 1}`} inputMode="decimal" placeholder="0.00" value={row.haber} onChange={e => changeLine(row.id, 'haber', e.target.value)} /></td><td><button type="button" aria-label={`Quitar línea ${index + 1}`} disabled={form.detalles.length <= 2} onClick={() => { setError(''); setForm(old => ({ ...old, detalles: old.detalles.filter(line => line.id !== row.id) })); requestAnimationFrame(() => document.getElementById('agregar-linea')?.focus()) }}>Quitar</button></td></tr>})}
          </tbody></table></div>
          <button id="agregar-linea" type="button" onClick={() => { setError(''); setForm(old => ({ ...old, detalles: [...old.detalles, linea()] })) }}>Agregar línea</button>
          <MonedaAsientoFields empresaId={empresaId} fecha={form.fecha} moneda={form.moneda ?? 'GTQ'} tasa={form.tipoCambio ?? '1'} fuente={form.fuenteTipoCambio ?? ''} onChange={(moneda, tipoCambio, fuenteTipoCambio) => { setError(''); setForm(old => ({ ...old, moneda, tipoCambio, fuenteTipoCambio, fechaTipoCambio: old.fecha })) }} />
          <p>Totales en moneda del documento: {form.moneda ?? 'GTQ'}.</p>
          <div className="nuevo-asiento-totales" role="status">{sum ? <><span>Debe: <strong>{importe(sum.debe)}</strong></span><span>Haber: <strong>{importe(sum.haber)}</strong></span><span>Diferencia: <strong>{importe(sum.debe - sum.haber)}</strong></span></> : 'Revisa el formato de los importes para calcular los totales.'}</div>
          <p className={`asiento-balance ${!sum || sum.debe !== sum.haber ? 'unbalanced' : ''}`} role="status">{!sum ? 'Importes inválidos' : sum.debe === 0n && sum.haber === 0n ? 'Sin importes: completa las líneas' : sum.debe === sum.haber ? 'Asiento cuadrado' : 'Asiento descuadrado'}</p>
          {form.moneda === 'USD' && baseGTQ && <p role="status">Equivalente GTQ: Debe {importe(baseGTQ.debe)} · Haber {importe(baseGTQ.haber)}.</p>}
          <p id="validacion-asiento" className="form-help" aria-live="polite">{validation ?? 'Listo para guardar. El servidor validará el asiento.'}</p>
          <button className="primary-button" type="submit" aria-describedby="validacion-asiento" disabled={Boolean(validation) || saving}>{saving ? 'Guardando…' : 'Guardar asiento'}</button>
        </fieldset>
        {error && <p className="message error" role="alert">{error}</p>}
      </form>}
  </dialog>
}
