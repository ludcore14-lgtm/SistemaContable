import ImportarCatalogo from '../../components/ImportarCatalogo'
import {puede} from '../../api/sesion'
import ModalOperacion from '../../components/ModalOperacion'
import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { cuentasApi } from '../../api/cuentas'
import { descendientes, filasVisibles } from './tree'
import { tiposCuenta } from './types'
import type { Cuenta, CuentaForm, TipoCuenta } from './types'

const empty: CuentaForm = { codigo: '', nombre: '', tipo: 'Activo', cuentaPadreId: null, activa: true }

export function CuentaWorkspace({ empresaId }: { empresaId: string }) {
  const [abrir,setAbrir]=useState(false)
  const [cuentas, setCuentas] = useState<Cuenta[]>([])
  const [loading, setLoading] = useState(true)
  const [ready, setReady] = useState(false)
  const [busy, setBusy] = useState(false)
  const lock = useRef(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [attempt, setAttempt] = useState(0)
  const [editing, setEditing] = useState<string | null>(null)
  const [form, setForm] = useState<CuentaForm>(empty)
  const [query, setQuery] = useState('')
  const [soloActivas, setSoloActivas] = useState(false)
  const [collapsed, setCollapsed] = useState<Set<string>>(new Set())
  const codeInput = useRef<HTMLInputElement>(null)
  useEffect(() => {
    const controller = new AbortController()
    cuentasApi.listar(empresaId, controller.signal).then(data => { setCuentas(data); setReady(true) })
      .catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [empresaId, attempt])

  function reset(parent?: Cuenta) {
    setEditing(null)
    setForm({ ...empty, cuentaPadreId: parent?.id ?? null, tipo: parent?.tipo ?? 'Activo' })
    codeInput.current?.focus()
  }
  const forbidden = editing ? descendientes(cuentas, editing) : new Set<string>()
  const parents = cuentas.filter(c => c.activa && !forbidden.has(c.id))
  const rows = filasVisibles(cuentas, query, soloActivas, collapsed)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (lock.current) return
    const normalized = { ...form, codigo: form.codigo.trim().toUpperCase(), nombre: form.nombre.trim() }
    if (!normalized.codigo || !normalized.nombre) { setError('El código y el nombre son obligatorios.'); return }
    if (cuentas.some(c => c.id !== editing && c.codigo.trim().toUpperCase() === normalized.codigo)) { setError('Ya existe una cuenta con ese código.'); return }
    lock.current = true
    setBusy(true); setError(''); setNotice('')
    try {
      const saved = await cuentasApi.guardar(empresaId, normalized, editing)
      setCuentas(current => editing ? current.map(c => c.id === saved.id ? saved : c) : [...current, saved])
      setCollapsed(new Set())
      reset()
      setNotice(editing ? 'Cuenta actualizada.' : 'Cuenta creada.')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo guardar la cuenta.') }
    finally { lock.current = false; setBusy(false) }
  }

  async function deactivate(cuenta: Cuenta) {
    if (lock.current || !window.confirm(`¿Desactivar ${cuenta.codigo} — ${cuenta.nombre}?`)) return
    lock.current = true
    setBusy(true); setError(''); setNotice('')
    try {
      await cuentasApi.desactivar(empresaId, cuenta.id)
      setCuentas(current => current.map(c => c.id === cuenta.id ? { ...c, activa: false } : c))
      if (editing === cuenta.id) reset()
      setNotice('Cuenta desactivada.')
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo desactivar la cuenta.') }
    finally { lock.current = false; setBusy(false) }
  }

  return <>
    {error && <p role="alert" className="message error">{error}</p>}
    {notice && <p role="status" className="message success">{notice}</p>}
    <div className="accounts-workspace">
      <section className="empresa-list" aria-label="Jerarquía de cuentas" aria-busy={loading}>
        <div className="list-heading"><h2>Cuentas de la empresa</h2><span className="count">{cuentas.length}</span></div>
        <div className="account-toolbar">{puede('contabilidad.cuentas.crear')&&<ImportarCatalogo titulo="Importar plan de cuentas" base={`/api/empresas/${empresaId}/cuentas-contables`} limite={1000} columnas={[{clave:'codigo',titulo:'Código'},{clave:'nombre',titulo:'Nombre'},{clave:'tipo',titulo:'Tipo'},{clave:'padre',titulo:'Código padre',opcional:true}]} nota="Usa tu propia nomenclatura. Indica el código padre para cada subcuenta; puede estar en el mismo archivo. Tipos: Activo, Pasivo, Patrimonio, Ingreso, Costo y Gasto. Las cuentas existentes se conservan y no se cargan saldos." alGuardar={()=>setAttempt(v=>v+1)}/>}
          <label>Buscar<input type="search" placeholder="Código o nombre" value={query} onChange={e => setQuery(e.target.value)} /></label>
          <label className="checkbox"><input type="checkbox" checked={soloActivas} onChange={e => setSoloActivas(e.target.checked)} /> Solo activas</label>
          <button disabled={busy || loading} onClick={() => { setLoading(true); setReady(false); setError(''); setAttempt(attempt + 1) }}>Actualizar</button>
          <button onClick={() => setCollapsed(new Set())}>Expandir todo</button>
          <button onClick={() => setCollapsed(new Set(cuentas.map(c => c.id)))}>Contraer todo</button>
        </div>
        {loading ? <p role="status" className="empty-state">Cargando cuentas…</p> : !ready ? <p className="empty-state">No se pudieron cargar las cuentas. Pulsa Actualizar para reintentar.</p> : rows.length === 0 ? <p className="empty-state">{cuentas.length ? 'No hay coincidencias.' : 'Crea la primera cuenta de esta empresa.'}</p> :
          <div className="table-wrap"><table><thead><tr><th>Cuenta</th><th>Tipo / Estado</th><th>Acciones</th></tr></thead><tbody>
            {rows.map(({ cuenta, depth, hasChildren }) => <tr key={cuenta.id}>
              <td><div className="account-name" style={{ paddingLeft: depth * 20 }}>
                {hasChildren ? <button className="expand-button" aria-label={`${collapsed.has(cuenta.id) && !query.trim() ? 'Expandir' : 'Contraer'} ${cuenta.codigo}`} aria-expanded={!!query.trim() || !collapsed.has(cuenta.id)} disabled={!!query.trim()} onClick={() => setCollapsed(current => { const next = new Set(current); if (next.has(cuenta.id)) next.delete(cuenta.id); else next.add(cuenta.id); return next })}>{collapsed.has(cuenta.id) && !query.trim() ? '+' : '−'}</button> : <span className="leaf-mark">·</span>}
                <div><strong>{cuenta.codigo}</strong>{cuenta.nombre}</div>
              </div></td>
              <td>{cuenta.tipo}<span className={cuenta.activa ? 'status' : 'inactive-status'}>{cuenta.activa ? 'Activa' : 'Inactiva'}</span></td>
              <td><div className="account-actions">
                <button disabled={busy} onClick={() => { setAbrir(true);setEditing(cuenta.id); setForm({ codigo: cuenta.codigo, nombre: cuenta.nombre, tipo: cuenta.tipo, cuentaPadreId: cuenta.cuentaPadreId, activa: cuenta.activa }); setError(''); setNotice(''); codeInput.current?.focus() }}>Editar</button>
                <button disabled={busy || !cuenta.activa} onClick={() => {setAbrir(true);reset(cuenta)}}>+ Subcuenta</button>
                {cuenta.activa && <button className="danger" disabled={busy || cuentas.some(c => c.cuentaPadreId === cuenta.id && c.activa)} title="La cuenta debe estar sin subcuentas activas para desactivarla" onClick={() => void deactivate(cuenta)}>Desactivar</button>}
              </div></td>
            </tr>)}
          </tbody></table></div>}
      </section>
      <button type="button" onClick={()=>{reset();setAbrir(true)}}>Nueva cuenta</button>{abrir&&<ModalOperacion titulo={editing?"Editar cuenta":"Nueva cuenta"} cerrar={()=>setAbrir(false)}><form className="empresa-form account-form" onSubmit={save}>
        <div className="form-heading"><h2>{editing ? 'Editar cuenta' : 'Nueva cuenta'}</h2><button type="button" disabled={busy} onClick={() => reset()}>{editing ? 'Cancelar' : 'Limpiar'}</button></div>
        <fieldset disabled={busy || loading || !ready}>
          <label>Código<input ref={codeInput} required maxLength={20} value={form.codigo} onChange={e => setForm({ ...form, codigo: e.target.value })} placeholder="Ej. 1.1.01" /></label>
          <label>Nombre<input required maxLength={200} value={form.nombre} onChange={e => setForm({ ...form, nombre: e.target.value })} placeholder="Ej. Caja general" /></label>
          <label>Tipo<select value={form.tipo} onChange={e => setForm({ ...form, tipo: e.target.value as TipoCuenta })}>{tiposCuenta.map(tipo => <option key={tipo}>{tipo}</option>)}</select></label>
          <label>Cuenta padre<select value={form.cuentaPadreId ?? ''} onChange={e => setForm({ ...form, cuentaPadreId: e.target.value || null })}>
            <option value="">Sin padre (cuenta raíz)</option>
            {form.cuentaPadreId && !parents.some(c => c.id === form.cuentaPadreId) && <option disabled value={form.cuentaPadreId}>Padre no disponible: selecciona otro</option>}
            {parents.map(c => <option key={c.id} value={c.id}>{c.codigo} — {c.nombre}</option>)}
          </select></label>
          {editing && !form.activa && <button type="button" onClick={() => setForm({ ...form, activa: true })}>Reactivar al guardar</button>}
          <button className="primary-button" type="submit">{busy ? 'Guardando…' : editing ? 'Guardar cambios' : 'Crear cuenta'}</button>
        </fieldset>
        <p className="form-help">Las cuentas se desactivan desde la lista. Primero desactiva sus subcuentas activas.</p>
      </form></ModalOperacion>}
    </div>
  </>
}
