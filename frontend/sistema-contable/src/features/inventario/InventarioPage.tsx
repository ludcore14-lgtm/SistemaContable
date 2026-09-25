import { useEffect, useRef, useState } from 'react'
import { empresasApi } from '../../api/empresas'
import type { Empresa } from '../../api/empresas'
import { inventarioApi } from '../../api/inventario'
import type { CatalogoForm, CatalogoInventario, TipoCatalogo } from '../../api/inventario'
import { validarCatalogo } from './validar'
import { tiposProducto, nombreTipoProducto } from './tiposProducto'
import './inventario.css'

const titulos = { productos: 'Artículos', unidades: 'Unidades de medida', bodegas: 'Bodegas' }
const singular = { productos: 'artículo', unidades: 'unidad de medida', bodegas: 'bodega' }
const vacio = (): CatalogoForm => ({codigo: '',nombre: '',unidadMedidaId: '',bodegaPredeterminadaId: '',tipoProducto: '',permiteDecimales: false,})
type Catalogos = Record<TipoCatalogo, CatalogoInventario[]>

export default function InventarioPage() {
  const [empresas, setEmpresas] = useState<Empresa[]>([])
  const [empresaId, setEmpresaId] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    empresasApi.listar(controller.signal).then(data => { if (!controller.signal.aborted) { setEmpresas(data); setEmpresaId(data[0]?.id ?? '') } })
      .catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [attempt])
  const empresa = empresas.find(e => e.id === empresaId)
  return <main className="app-shell inventario-page">
    <header className="topbar"><div><p className="eyebrow">Inventarios / Catálogos</p><h1>Inventarios</h1><p className="subtitle">Organiza tus artículos, unidades de medida y bodegas por empresa.</p></div></header>
    <p className="form-help inventario-alcance">Registra primero unidades y bodegas; luego asigna a cada artículo su bodega predeterminada y tipo. Las existencias y movimientos se incorporarán en la siguiente etapa.</p>
    {loading ? <p role="status">Cargando empresas…</p> : error ? <p className="message error" role="alert">{error} <button onClick={() => { setError(''); setLoading(true); setAttempt(i => i + 1) }}>Reintentar</button></p>
      : !empresas.length ? <p className="empty-state">Registra una empresa antes de configurar inventarios.</p>
      : <><label className="company-select">Empresa<select disabled={busy} value={empresaId} onChange={e => setEmpresaId(e.target.value)}>{empresas.map(e => <option key={e.id} value={e.id}>{e.nombre}</option>)}</select></label>
        {empresa && <CatalogosEmpresa key={empresa.id} empresa={empresa} onBusy={setBusy} />}</>}
  </main>
}

function CatalogosEmpresa({ empresa, onBusy }: { empresa: Empresa; onBusy: (busy: boolean) => void }) {
  const [tipo, setTipo] = useState<TipoCatalogo>('productos')
  const [data, setData] = useState<Catalogos>({ productos: [], unidades: [], bodegas: [] })
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [attempt, setAttempt] = useState(0)
  const [form, setForm] = useState(vacio)
  const [editing, setEditing] = useState<string | null>(null)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [search, setSearch] = useState('')
  const [estado, setEstado] = useState('todos')
  const [saving, setSaving] = useState(false)
  const submitting = useRef(false)
  const formTitle = useRef<HTMLHeadingElement>(null)
  useEffect(() => {
    const controller = new AbortController()
    Promise.all([inventarioApi.listar(empresa.id, 'productos', controller.signal), inventarioApi.listar(empresa.id, 'unidades', controller.signal), inventarioApi.listar(empresa.id, 'bodegas', controller.signal)])
      .then(([productos, unidades, bodegas]) => { if (!controller.signal.aborted) setData({ productos, unidades, bodegas }) })
      .catch((e: Error) => { if (!controller.signal.aborted) setLoadError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [empresa.id, attempt])
  const validacion = validarCatalogo(form, tipo, data.unidades, data.bodegas)
  const actualizarFila = (row: CatalogoInventario) => setData(old => ({ ...old, [row.tipo]: [...old[row.tipo].filter(x => x.id !== row.id), row].sort((a, b) => a.codigo.localeCompare(b.codigo, 'es', { numeric: true })) }))
  const reset = () => { setForm(vacio()); setEditing(null); setError('') }
  const cambiarTipo = (value: TipoCatalogo) => { setTipo(value); reset(); setSearch(''); setEstado('todos'); setNotice('') }
  const busy = (value: boolean) => { submitting.current = value; setSaving(value); onBusy(value) }
  async function guardar(event: React.SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    if (validacion) { setError(validacion); return }
    busy(true); setError(''); setNotice('')
    try {
      const row = await inventarioApi.guardar(empresa.id, tipo, editing, form)
      actualizarFila(row); reset(); setSearch(''); setEstado('todos'); setNotice(`${row.codigo} — ${row.nombre}: guardado correctamente.`)
    } catch (e) { setError(`${(e as Error).message} Los datos permanecen en el formulario.`) }
    finally { busy(false) }
  }
  async function cambiarEstado(row: CatalogoInventario) {
    if (submitting.current) return
    busy(true); setError(''); setNotice('')
    try {
      const result = await inventarioApi.estado(empresa.id, row, !row.activo)
      actualizarFila(result); setNotice(`${row.codigo}: ${result.activo ? 'activado' : 'desactivado'} correctamente.`)
    } catch (e) { setError((e as Error).message) }
    finally { busy(false) }
  }
  const rows = data[tipo].filter(row => (estado === 'todos' || row.activo === (estado === 'activos')) && `${row.codigo} ${row.nombre}`.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
  return <>
    <div className="inventario-tabs" aria-label="Catálogos de inventarios">{(Object.keys(titulos) as TipoCatalogo[]).map(key => <button key={key} disabled={saving} aria-pressed={tipo === key} onClick={() => cambiarTipo(key)}>{titulos[key]}</button>)}</div>
    {error && <p role="alert" className="message error">{error}</p>}{notice && <p role="status" className="message success">{notice}</p>}
    {loading ? <p role="status">Cargando catálogos…</p> : loadError ? <p className="message error" role="alert">{loadError} <button onClick={() => { setLoadError(''); setLoading(true); setAttempt(i => i + 1) }}>Reintentar</button></p> : <>
      {!empresa.activa && <p className="form-help">Empresa inactiva: solo consulta.</p>}
      <div className="inventario-workspace">
        <section className="empresa-list" aria-label={titulos[tipo]}>
          <div className="list-heading"><h2>{titulos[tipo]}</h2><button disabled={saving} onClick={() => { setLoading(true); setLoadError(''); setAttempt(i => i + 1) }}>Actualizar</button></div>
          <div className="account-toolbar"><label>Buscar<input value={search} onChange={e => setSearch(e.target.value)} placeholder="Código o nombre" /></label><label>Estado<select value={estado} onChange={e => setEstado(e.target.value)}><option value="todos">Todos</option><option value="activos">Activos</option><option value="inactivos">Inactivos</option></select></label></div>
          <p className="form-help inventario-count" role="status">{rows.length} de {data[tipo].length} registros</p>
          {!rows.length ? <p className="empty-state">{data[tipo].length ? 'No hay coincidencias con los filtros.' : `Todavía no hay registros en ${titulos[tipo].toLowerCase()}.`}</p> : <div className="table-wrap" tabIndex={0} role="region" aria-label={`Listado de ${titulos[tipo]}`}><table>
            <caption className="sr-only">{titulos[tipo]} de {empresa.nombre}</caption><thead><tr><th>Código / Nombre</th>{tipo === 'productos' && <><th>Unidad base</th><th>Bodega predeterminada</th><th>Tipo de artículo</th></>}<th>Estado</th><th>Acciones</th></tr></thead><tbody>{rows.map(row => <tr key={row.id}><td><strong>{row.codigo}</strong>{row.nombre}</td>{tipo === 'productos' && <><td>{data.unidades.find(u => u.id === row.unidadMedidaId)?.nombre ?? 'Unidad no disponible'}</td><td>{data.bodegas.find(b => b.id === row.bodegaPredeterminadaId)?.nombre ?? 'Pendiente de completar'}</td><td>{nombreTipoProducto(row.tipoProducto)}</td></>}<td>{row.activo ? 'Activo' : 'Inactivo'}</td><td><div className="account-actions"><button disabled={saving || !empresa.activa} aria-label={`Editar ${row.codigo}`} onClick={() => { setEditing(row.id); setForm({ codigo: row.codigo, nombre: row.nombre, unidadMedidaId: row.unidadMedidaId ?? '', bodegaPredeterminadaId: row.bodegaPredeterminadaId ?? '', tipoProducto: row.tipoProducto ?? '', permiteDecimales: row.permiteDecimales ?? false }); setError(''); setNotice(''); formTitle.current?.focus() }}>Editar</button><button disabled={saving || !empresa.activa} aria-label={`${row.activo ? 'Desactivar' : 'Activar'} ${row.codigo}`} onClick={() => void cambiarEstado(row)}>{row.activo ? 'Desactivar' : 'Activar'}</button></div></td></tr>)}</tbody>
          </table></div>}
        </section>
        <form className="empresa-form inventario-form" noValidate onSubmit={guardar} aria-busy={saving}>
          <h2 ref={formTitle} tabIndex={-1}>{editing ? 'Editar' : 'Registrar'} {singular[tipo]}</h2>
          <fieldset disabled={saving || !empresa.activa}>
            <label>Código<input required maxLength={30} value={form.codigo} onChange={e => { setError(''); setForm({ ...form, codigo: e.target.value }) }} placeholder={tipo === 'productos' ? 'Ej. PROD-001' : tipo === 'unidades' ? 'Ej. UND' : 'Ej. CENTRAL'} /><small>Único en este catálogo de la empresa.</small></label>
            <label>Nombre<input required maxLength={200} value={form.nombre} onChange={e => { setError(''); setForm({ ...form, nombre: e.target.value }) }} /></label>
            {tipo === 'productos' && <label>Unidad base<select required disabled={Boolean(editing)} value={form.unidadMedidaId} onChange={e => { setError(''); setForm({ ...form, unidadMedidaId: e.target.value }) }}><option value="">Selecciona una unidad</option>{data.unidades.filter(u => u.activo || u.id === form.unidadMedidaId).map(u => <option key={u.id} value={u.id}>{u.codigo} — {u.nombre}</option>)}</select><small>{editing ? 'La unidad base se conserva para mantener consistencia en las cantidades.' : 'Cada artículo se registrará en esta unidad, sin conversiones automáticas.'}</small></label>}
            {tipo === 'productos' && !data.unidades.some(u => u.activo) && <p className="message">Primero registra una unidad de medida en la pestaña correspondiente.</p>}
            {tipo === 'unidades' && (
            <label> <span> <input type="checkbox" checked={form.permiteDecimales} onChange={e => { setError(''); setForm({ ...form, permiteDecimales: e.target.checked }); }} /> {' '}Permite cantidades decimales </span> <small> Si está habilitado, esta unidad permitirá cantidades con un máximo de 4 decimales. Si está deshabilitado, solo permitirá cantidades enteras. </small> </label>)}
            {tipo === 'productos' && <>
              <label>Bodega predeterminada<select required value={form.bodegaPredeterminadaId} onChange={e => { setError(''); setForm({ ...form, bodegaPredeterminadaId: e.target.value }) }}><option value="">Selecciona una bodega</option>{data.bodegas.filter(b => b.activo || b.id === form.bodegaPredeterminadaId).map(b => <option key={b.id} value={b.id} disabled={!b.activo}>{b.codigo} — {b.nombre}{b.activo ? '' : ' (inactiva)'}</option>)}</select><small>Destino inicial del artículo. Cambiarlo no registra entradas ni traslada existencias.</small></label>
              {!data.bodegas.some(b => b.activo) && <p className="message">Primero registra una bodega en la pestaña Bodegas.</p>}
              <label>Tipo de artículo<select required value={form.tipoProducto} onChange={e => { setError(''); setForm({ ...form, tipoProducto: e.target.value }) }}><option value="">Selecciona un tipo</option>{tiposProducto.map(t => <option key={t.valor} value={t.valor}>{t.nombre}</option>)}</select><small>Clasificación inicial editable. Podremos ampliar las opciones más adelante.</small></label>
            </>}
            <p className="form-help" id="validacion-catalogo" aria-live="polite">{validacion ?? 'Datos listos para guardar.'}</p>
            <button type="submit" className="primary-button" aria-describedby="validacion-catalogo" disabled={saving || Boolean(validacion)}>{saving ? 'Guardando…' : editing ? 'Guardar cambios' : `Crear ${singular[tipo]}`}</button>
            <button type="button" onClick={reset}>{editing ? 'Cancelar edición' : 'Limpiar'}</button>
          </fieldset>
        </form>
      </div>
    </>}
  </>
}
