import { sinCerosDecimales } from '../../utils/numeros'
import CargaCatalogos from './CargaCatalogos'
import { puede } from '../../api/sesion'
import ModalOperacion from '../../components/ModalOperacion'
import '../../components/documentosOperacion.css'
import { request } from '../../api/client'
import { convertirPrecioUSD } from './precioVenta'
import { useEffect, useRef, useState } from 'react'
import { empresasApi } from '../../api/empresas'
import type { Empresa } from '../../api/empresas'
import { inventarioApi } from '../../api/inventario'
import type { CatalogoForm, CatalogoInventario, TipoCatalogo } from '../../api/inventario'
import { validarCatalogo } from './validar'
import { nombreTipoProducto } from './tiposProducto'
import './inventario.css'

const titulos = { productos: 'Artículos', unidades: 'Unidades de medida', bodegas: 'Bodegas' }
const singular = { productos: 'artículo', unidades: 'unidad de medida', bodegas: 'bodega' }
const codigoBodega = (nombre: string) => `BDG-${nombre.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toUpperCase().replace(/[^A-Z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 25)}`
const vacio = (): CatalogoForm => ({codigo: '',nombre: '',unidadMedidaId: '',bodegaPredeterminadaId: '',tipoProducto: '',permiteDecimales: false,precioVentaGTQ:'',precioVentaUSD:'',imagenDataUrl:'',tiendaVisible:false})
async function prepararImagen(file: File): Promise<string> {
  if (!['image/jpeg','image/png','image/webp'].includes(file.type)) throw new Error('Usa una imagen JPG, PNG o WebP.')
  const image = await createImageBitmap(file)
  const scale = Math.min(1, 420 / Math.max(image.width, image.height))
  const canvas = document.createElement('canvas'); canvas.width = Math.max(1, Math.round(image.width * scale)); canvas.height = Math.max(1, Math.round(image.height * scale))
  const context = canvas.getContext('2d'); if (!context) throw new Error('No se pudo preparar la imagen.')
  context.drawImage(image, 0, 0, canvas.width, canvas.height); image.close()
  const data = canvas.toDataURL('image/webp', .72)
  if (data.length > 400_000) throw new Error('La imagen es muy pesada. Elige una imagen más ligera.')
  return data
}
type TipoArticulo={id:string;codigo:string;nombre:string;comportamiento:string;prefijo:string;activo:boolean}
type Catalogos = Record<TipoCatalogo, CatalogoInventario[]>

export default function InventarioPage({ tipoInicial = 'productos' }: { tipoInicial?: TipoCatalogo }) {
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
  return <main className="app-shell documento-operacion inventario-page">
    <header className="topbar"><div><p className="eyebrow">Inventarios / {tipoInicial === 'productos' ? 'Artículos' : titulos[tipoInicial]}</p><h1>{tipoInicial === 'productos' ? 'Artículos' : titulos[tipoInicial]}</h1><p className="subtitle">Organiza tus artículos, unidades de medida y bodegas por empresa.</p></div></header>
    <p className="form-help inventario-alcance">Registra primero unidades y bodegas; luego asigna a cada artículo su bodega predeterminada y tipo. La carga de catálogos no modifica existencias; estas se registran en Movimientos de bodega.</p>
    {loading ? <p role="status">Cargando empresas…</p> : error ? <p className="message error" role="alert">{error} <button onClick={() => { setError(''); setLoading(true); setAttempt(i => i + 1) }}>Reintentar</button></p>
      : !empresas.length ? <p className="empty-state">Registra una empresa antes de configurar inventarios.</p>
      : <><label className="company-select">Empresa<select disabled={busy} value={empresaId} onChange={e => setEmpresaId(e.target.value)}>{empresas.map(e => <option key={e.id} value={e.id}>{e.nombre}</option>)}</select></label>
        {empresa && <CatalogosEmpresa key={`${empresa.id}-${tipoInicial}`} empresa={empresa} onBusy={setBusy} tipoInicial={tipoInicial} />}</>}
  </main>
}

function CatalogosEmpresa({ empresa, onBusy, tipoInicial }: { empresa: Empresa; onBusy: (busy: boolean) => void; tipoInicial: TipoCatalogo }) {
  const [tipos,setTipos]=useState<TipoArticulo[]>([])
  const [tipo] = useState<TipoCatalogo>(tipoInicial)
  const [data, setData] = useState<Catalogos>({ productos: [], unidades: [], bodegas: [] })
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [attempt, setAttempt] = useState(0)
  const [form, setForm] = useState(vacio)
  const [editing, setEditing] = useState<string | null>(null)
  const [formularioAbierto, setFormularioAbierto] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [search, setSearch] = useState('')
  const [estado, setEstado] = useState('todos')
  const [filtroTipoArticulo, setFiltroTipoArticulo] = useState('')
  const [saving, setSaving] = useState(false)
  const submitting = useRef(false)
  const formTitle = useRef<HTMLHeadingElement>(null)
  useEffect(() => {
    const controller = new AbortController()
    Promise.all([inventarioApi.listar(empresa.id, 'productos', controller.signal), inventarioApi.listar(empresa.id, 'unidades', controller.signal), inventarioApi.listar(empresa.id, 'bodegas', controller.signal),request<TipoArticulo[]>(`/api/empresas/${empresa.id}/tipos-articulo`,{signal:controller.signal})])
      .then(([productos, unidades, bodegas, tipos]) => { if (!controller.signal.aborted) {setData({ productos, unidades, bodegas });setTipos(tipos)} })
      .catch((e: Error) => { if (!controller.signal.aborted) setLoadError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [empresa.id, attempt])
  const [tasa, setTasa] = useState<{tipoCambio: number;fecha: string} | null>(null)
  const [errorTasa,setErrorTasa] = useState('')
  const [intentoTasa,setIntentoTasa] = useState(0)
  useEffect(() => { const c = new AbortController(); request<{tipoCambio:number;fecha:string}>(`/api/empresas/${empresa.id}/inventario-tipo-cambio`,{signal:c.signal}).then(t=>{setTasa(t);setErrorTasa('')}).catch(e=>{if(!c.signal.aborted)setErrorTasa(e.message)}); return ()=>c.abort() },[empresa.id,intentoTasa])
  const precioUSD = (form.tipoProducto === 'Venta'||form.tipoProducto === 'Servicio') ? convertirPrecioUSD(form.precioVentaGTQ ?? '', tasa?.tipoCambio.toString() ?? '') : ''
  const validacion = validarCatalogo(form, tipo, data.unidades, data.bodegas)
  const actualizarFila = (row: CatalogoInventario) => setData(old => ({ ...old, [row.tipo]: [...old[row.tipo].filter(x => x.id !== row.id), row].sort((a, b) => a.codigo.localeCompare(b.codigo, 'es', { numeric: true })) }))
  const reset = () => { setForm(vacio()); setEditing(null); setError('') }
  const busy = (value: boolean) => { submitting.current = value; setSaving(value); onBusy(value) }
  async function guardar(event: React.SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    if (validacion) { setError(validacion); return }
    if (tipo === "productos" && (form.tipoProducto === "Venta"||form.tipoProducto === "Servicio") && form.precioVentaGTQ?.trim() && !precioUSD) {setError("Espera la consulta de Banguat o reintenta antes de guardar el precio.");return}
    busy(true); setError(''); setNotice('')
    try {
      const row = await inventarioApi.guardar(empresa.id, tipo, editing, {...form,precioVentaGTQ:(form.tipoProducto === "Venta"||form.tipoProducto === "Servicio") ? form.precioVentaGTQ : "",precioVentaUSD:precioUSD})
      actualizarFila(row); setFormularioAbierto(false); reset(); setSearch(''); setEstado('todos'); setFiltroTipoArticulo(''); setNotice(`${row.codigo} — ${row.nombre}: guardado correctamente.`)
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
  const nombreTipoArticulo = (row: CatalogoInventario) => tipos.find(t => t.id === row.tipoArticuloId)?.nombre ?? nombreTipoProducto(row.tipoProducto)
  const tiposDisponibles = [...new Set(data.productos.map(nombreTipoArticulo))].sort((a, b) => a.localeCompare(b, 'es'))
  const rows = data[tipo].filter(row => (estado === 'todos' || row.activo === (estado === 'activos')) && (tipo !== 'productos' || !filtroTipoArticulo || nombreTipoArticulo(row) === filtroTipoArticulo) && `${row.codigo} ${row.nombre}`.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
  return <>
    {empresa.activa&&puede('inventario.catalogo.crear')&&<CargaCatalogos empresa={empresa.id} guardado={()=>{setLoading(true);setLoadError('');setAttempt(i=>i+1);setNotice('Carga masiva completada.')}}/>}
    {error && <p role="alert" className="message error">{error}</p>}{notice && <p role="status" className="message success">{notice}</p>}
    {loading ? <p role="status">Cargando catálogos…</p> : loadError ? <p className="message error" role="alert">{loadError} <button onClick={() => { setLoadError(''); setLoading(true); setAttempt(i => i + 1) }}>Reintentar</button></p> : <>
      {!empresa.activa && <p className="form-help">Empresa inactiva: solo consulta.</p>}
      <div className="inventario-workspace">
        <section className="empresa-list" aria-label={titulos[tipo]}>
          <div className="list-heading"><h2>{titulos[tipo]}</h2><button disabled={saving} onClick={() => { setLoading(true); setLoadError(''); setAttempt(i => i + 1) }}>Actualizar</button></div>
          <div className="account-toolbar"><label>Buscar<input value={search} onChange={e => setSearch(e.target.value)} placeholder="Código o nombre" /></label>{tipo === 'productos' && <label>Tipo de artículo<select value={filtroTipoArticulo} onChange={e => setFiltroTipoArticulo(e.target.value)}><option value="">Todos los tipos · {data.productos.length}</option>{tiposDisponibles.map(nombre => <option key={nombre} value={nombre}>{nombre} · {data.productos.filter(row => nombreTipoArticulo(row) === nombre).length}</option>)}</select></label>}<label>Estado<select value={estado} onChange={e => setEstado(e.target.value)}><option value="todos">Todos</option><option value="activos">Activos</option><option value="inactivos">Inactivos</option></select></label></div>
          <p className="form-help inventario-count" role="status">{rows.length} de {data[tipo].length} registros</p>
          {!rows.length ? <p className="empty-state">{data[tipo].length ? 'No hay coincidencias con los filtros.' : `Todavía no hay registros en ${titulos[tipo].toLowerCase()}.`}</p> : <div className="table-wrap" tabIndex={0} role="region" aria-label={`Listado de ${titulos[tipo]}`}><table>
            <caption className="sr-only">{titulos[tipo]} de {empresa.nombre}</caption><thead><tr><th>Código / Nombre</th>{tipo === 'productos' && <><th>Unidad base</th><th>Bodega predeterminada</th><th>Tipo de artículo</th><th>Tienda web</th></>}<th>Estado</th><th>Acciones</th></tr></thead><tbody>{rows.map(row => <tr key={row.id}><td><strong>{row.codigo}</strong>{row.nombre}</td>{tipo === 'productos' && <><td>{data.unidades.find(u => u.id === row.unidadMedidaId)?.nombre ?? 'Unidad no disponible'}</td><td>{row.tipoProducto==='Servicio'?'No aplica':data.bodegas.find(b => b.id === row.bodegaPredeterminadaId)?.nombre ?? 'Pendiente de completar'}</td><td>{tipos.find(t=>t.id===row.tipoArticuloId)?.nombre??nombreTipoProducto(row.tipoProducto)}</td><td>{row.tiendaVisible ? 'Publicado' : 'Oculto'}</td></>}<td>{row.activo ? 'Activo' : 'Inactivo'}</td><td><div className="account-actions"><button disabled={saving || !empresa.activa} aria-label={`Editar ${row.codigo}`} onClick={() => { setFormularioAbierto(true); setEditing(row.id); setForm({ precioVentaGTQ: row.precioVentaGTQ ?? '', precioVentaUSD: row.precioVentaUSD ?? '', imagenDataUrl:row.imagenDataUrl??'', tiendaVisible:row.tiendaVisible??false, codigo: row.codigo, nombre: row.nombre, unidadMedidaId: row.unidadMedidaId ?? '', bodegaPredeterminadaId: row.bodegaPredeterminadaId ?? '', tipoProducto: row.tipoProducto ?? '', tipoArticuloId:row.tipoArticuloId??'', permiteDecimales: row.permiteDecimales ?? false }); setError(''); setNotice(''); formTitle.current?.focus() }}>Editar</button><button disabled={saving || !empresa.activa} aria-label={`${row.activo ? 'Desactivar' : 'Activar'} ${row.codigo}`} onClick={() => void cambiarEstado(row)}>{row.activo ? 'Desactivar' : 'Activar'}</button></div></td></tr>)}</tbody>
          </table></div>}
        </section>
        <button type="button" disabled={saving || !empresa.activa} onClick={() => { reset(); setFormularioAbierto(true) }}>Registrar {singular[tipo]}</button>{formularioAbierto && <ModalOperacion titulo={`${editing ? "Editar" : "Registrar"} ${singular[tipo]}`} cerrar={() => { if (!saving) setFormularioAbierto(false) }}><form className="empresa-form inventario-form" noValidate onSubmit={guardar} aria-busy={saving}>
          <h2 ref={formTitle} tabIndex={-1}>{editing ? 'Editar' : 'Registrar'} {singular[tipo]}</h2>
          <fieldset disabled={saving || !empresa.activa}>
            <label>Código<input required={tipo!=='productos'} readOnly={tipo==='productos'||(tipo==='bodegas'&&!editing)} maxLength={30} value={tipo==='bodegas'&&!editing?codigoBodega(form.nombre):form.codigo} onChange={e => { setError(''); setForm({ ...form, codigo: e.target.value }) }} placeholder={tipo === 'productos' ? 'Automático según el tipo de artículo' : tipo === 'unidades' ? 'Ej. UND' : 'Se genera como BDG-NOMBRE'} /><small>{tipo==='productos'?'Los códigos existentes se conservan. Los nuevos usan el prefijo del tipo.':tipo==='bodegas'&&!editing?'Kensei genera el código con BDG- y el nombre de la bodega.':'Único en este catálogo de la empresa.'}</small></label>
            <label>Nombre<input required maxLength={200} value={form.nombre} onChange={e => { setError(''); setForm({ ...form, nombre: e.target.value, ...(tipo==='bodegas'&&!editing?{codigo:codigoBodega(e.target.value)}:{}) }) }} /></label>
            {tipo === 'productos' && <label>Imagen del producto<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={e=>{const input=e.currentTarget;const file=input.files?.[0];if(!file)return;void prepararImagen(file).then(imagenDataUrl=>{setForm(old=>({...old,imagenDataUrl}));setError('')}).catch(err=>setError(err instanceof Error?err.message:'No se pudo cargar la imagen.')).finally(()=>{input.value=''})}}/><small>JPG, PNG o WebP. Kensei optimiza la imagen para mostrarla en la caja.</small>{form.imagenDataUrl&&<div className="producto-imagen-edicion"><img src={form.imagenDataUrl} alt="Vista previa del producto"/><button type="button" disabled={saving} onClick={()=>setForm(old=>({...old,imagenDataUrl:''}))}>Quitar imagen</button></div>}</label>}
            {tipo === 'productos' && <label>Unidad base<select required disabled={Boolean(editing)} value={form.unidadMedidaId} onChange={e => { setError(''); setForm({ ...form, unidadMedidaId: e.target.value }) }}><option value="">Selecciona una unidad</option>{data.unidades.filter(u => u.activo || u.id === form.unidadMedidaId).map(u => <option key={u.id} value={u.id}>{u.codigo} — {u.nombre}</option>)}</select><small>{editing ? 'La unidad base se conserva para mantener consistencia en las cantidades.' : 'Cada artículo se registrará en esta unidad, sin conversiones automáticas.'}</small></label>}
            {tipo === 'productos' && !data.unidades.some(u => u.activo) && <p className="message">Primero registra una unidad de medida en la pestaña correspondiente.</p>}
            {tipo === 'unidades' && (
            <label> <span> <input type="checkbox" checked={form.permiteDecimales} onChange={e => { setError(''); setForm({ ...form, permiteDecimales: e.target.checked }); }} /> {' '}Permite cantidades decimales </span> <small> Si está habilitado, esta unidad permitirá cantidades con un máximo de 4 decimales. Si está deshabilitado, solo permitirá cantidades enteras. </small> </label>)}
            {tipo === 'productos' && <>
              {form.tipoProducto!=='Servicio'&&<label>Bodega predeterminada<select required value={form.bodegaPredeterminadaId} onChange={e => { setError(''); setForm({ ...form, bodegaPredeterminadaId: e.target.value }) }}><option value="">Selecciona una bodega</option>{data.bodegas.filter(b => b.activo || b.id === form.bodegaPredeterminadaId).map(b => <option key={b.id} value={b.id} disabled={!b.activo}>{b.codigo} — {b.nombre}{b.activo ? '' : ' (inactiva)'}</option>)}</select><small>Destino inicial del artículo. Cambiarlo no registra entradas ni traslada existencias.</small></label>}
              {form.tipoProducto!=='Servicio'&&!data.bodegas.some(b => b.activo) && <p className="message">Primero registra una bodega en la pestaña Bodegas.</p>}
              <label>Tipo de artículo<select required value={form.tipoArticuloId||tipos.find(t=>t.codigo===form.tipoProducto)?.id||''} onChange={e=>{const t=tipos.find(t=>t.id===e.target.value);setError('');setForm({...form,tipoArticuloId:t?.id||'',tipoProducto:t?.comportamiento||'',bodegaPredeterminadaId:t?.comportamiento==='Servicio'?'':form.bodegaPredeterminadaId,precioVentaGTQ:t?.comportamiento==='Venta'||t?.comportamiento==='Servicio'?form.precioVentaGTQ:'',precioVentaUSD:''})}}><option value="">Selecciona un tipo</option>{tipos.filter(t=>t.activo||t.id===form.tipoArticuloId).map(t=><option key={t.id} value={t.id}>{t.nombre} · {t.prefijo}</option>)}</select></label>

              {(form.tipoProducto === 'Venta'||form.tipoProducto === 'Servicio') && <>
              <label>Precio de venta GTQ<input type="number" min="0" max="9999999999.99" step="0.01" value={form.precioVentaGTQ ?? ''} onChange={e => setForm({...form,precioVentaGTQ:e.target.value})}/></label>
              {form.tipoProducto === 'Venta' && <label><span><input type="checkbox" checked={Boolean(form.tiendaVisible)} onChange={e => setForm({...form,tiendaVisible:e.target.checked})}/> Publicar en tienda en línea</span><small>Los compradores verán su nombre, imagen y precio. El pedido quedará pendiente de revisión y no rebajará existencias automáticamente.</small></label>}
              <label>Precio de venta USD<input readOnly value={precioUSD} placeholder="Calculado automáticamente"/><small>Precios finales por unidad, con IVA incluido cuando aplique.</small></label>
              {tasa && <p className="form-help">Banguat · {tasa.fecha}: Q{sinCerosDecimales(tasa.tipoCambio)} por USD 1. El precio USD se calcula dividiendo el precio GTQ entre esta tasa.</p>}
              {!tasa && <p role="status">{errorTasa || 'Consultando tipo de cambio de Banguat…'}</p>}
              <button type="button" disabled={saving} onClick={()=>{setErrorTasa('');setIntentoTasa(x=>x+1)}}>Actualizar tipo de cambio</button>
              </>}

            </>}
            <p className="form-help" id="validacion-catalogo" aria-live="polite">{validacion ?? 'Datos listos para guardar.'}</p>
            <button type="submit" className="primary-button" aria-describedby="validacion-catalogo" disabled={saving || Boolean(validacion)}>{saving ? 'Guardando…' : editing ? 'Guardar cambios' : `Crear ${singular[tipo]}`}</button>
            <button type="button" onClick={reset}>{editing ? 'Cancelar edición' : 'Limpiar'}</button>
          </fieldset>
        </form></ModalOperacion>}
      </div>
    </>}
  </>
}


