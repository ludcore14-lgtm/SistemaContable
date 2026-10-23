import {nuevoId} from '../../utils/identificadores'
import { sinCerosDecimales } from '../../utils/numeros'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import { useEffect, useState } from 'react'
import AjusteForm from './AjusteForm'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'

type Bodega = { id: string; codigo: string; nombre: string; activo: boolean }
type Articulo = Bodega & { unidad: string; tipoProducto: string | null ; bodegaPredeterminadaId: string | null ; permiteDecimales: boolean; valoracionActiva: boolean;ultimoCostoGTQ:number|null}
export type Opciones = { articulos: Articulo[]; bodegas: Bodega[] }
export type Existencia = { articuloId: string; codigo: string; articulo: string; bodegaId: string; bodega: string; unidad: string; cantidad: number;comprometido?:number;disponible?:number }
type Movimiento = { id: string; numero: number; fecha: string; tipo: string; esAjuste: boolean; articulo: string; codigo: string; unidad: string; origen: string | null; destino: string | null; cantidad: number; saldoOrigen: number | null; saldoDestino: number | null; motivo: string; referencia: string; usuario: string }
type Historial = { total: number; pagina: number; tamanoPagina: number; items: Movimiento[] }
const cantidadTexto = (n: number) => n.toLocaleString('es-GT', { maximumFractionDigits: 4 })
const mensaje = (e: unknown) => e instanceof Error ? e.message : 'No se pudo completar la operación.'

export default function MovimientosPage({ ajustes = false }: { ajustes?: boolean }) {
  const empresa = obtenerSesion()?.empresaId
  const base = `/api/empresas/${empresa}/${ajustes ? 'inventario-ajustes' : 'inventario-movimientos'}`
  const [opciones, setOpciones] = useState<Opciones>({ articulos: [], bodegas: [] })
  const [existencias, setExistencias] = useState<Existencia[]>([])
  const [historial, setHistorial] = useState<Historial>({ total: 0, pagina: 1, tamanoPagina: 50, items: [] })
  const [articuloFiltro, setArticuloFiltro] = useState(''); const [bodegaFiltro, setBodegaFiltro] = useState('')
  const [pagina, setPagina] = useState(1); const [version, setVersion] = useState(0)
  const [vista, setVista] = useState<'existencias' | 'historial'>(ajustes ? 'historial' : 'existencias')
  const [cargando, setCargando] = useState(true); const [error, setError] = useState('')
  useEffect(() => {
    const c = new AbortController()
    const filtros = new URLSearchParams({ pagina: String(pagina) })
    if (articuloFiltro) filtros.set('articuloId', articuloFiltro)
    if (bodegaFiltro) filtros.set('bodegaId', bodegaFiltro)
    Promise.all([
      request<Opciones>(`${base}/opciones`, { signal: c.signal }),
      request<Existencia[]>(`${base}/existencias`, { signal: c.signal }),
      request<Historial>(`${base}?${filtros}`, { signal: c.signal }),
    ]).then(([o, e, h]) => { setOpciones(o); setExistencias(e); setHistorial(h); setError('') })
      .catch(e => { if (!c.signal.aborted) setError(mensaje(e)) })
      .finally(() => { if (!c.signal.aborted) setCargando(false) })
    return () => c.abort()
  }, [base, articuloFiltro, bodegaFiltro, pagina, version])
  const actualizar = () => { setCargando(true); setVersion(v => v + 1) }
  const rows = existencias.filter(x => (!articuloFiltro || x.articuloId === articuloFiltro) && (!bodegaFiltro || x.bodegaId === bodegaFiltro))
  return <main className="app-shell documento-operacion movements-page">
    <header className="topbar"><div><p className="eyebrow">Inventarios</p><h1>{ajustes ? 'Ajustes de inventario' : 'Movimientos de bodega'}</h1><p>{ajustes ? 'Correcciones físicas y entre bodegas con motivo e historial.' : 'Entradas, salidas y traslados de la empresa activa.'}</p></div><button onClick={actualizar} disabled={cargando}>Actualizar</button></header>
    {error && <p className="message error" role="alert">{error}</p>}
    <div className="movements-layout">
      <section className="empresa-list">
        <div className="security-tabs" aria-label="Consulta de inventario"><button aria-pressed={vista === 'existencias'} onClick={() => setVista('existencias')}>Existencias</button><button aria-pressed={vista === 'historial'} onClick={() => setVista('historial')}>{ajustes ? 'Historial de ajustes' : 'Historial de movimientos'}</button></div>
        <div className="movement-filters"><label>Artículo<select value={articuloFiltro} onChange={e => { setCargando(true); setArticuloFiltro(e.target.value); setPagina(1) }}><option value="">Todos los artículos</option>{opciones.articulos.map(x => <option key={x.id} value={x.id}>{x.codigo} · {x.nombre}{!x.activo ? ' (inactivo)' : ''}</option>)}</select></label><label>Bodega<select value={bodegaFiltro} onChange={e => { setCargando(true); setBodegaFiltro(e.target.value); setPagina(1) }}><option value="">Todas las bodegas</option>{opciones.bodegas.map(x => <option key={x.id} value={x.id}>{x.codigo} · {x.nombre}{!x.activo ? ' (inactiva)' : ''}</option>)}</select></label></div>
        {cargando ? <p role="status" className="empty-state">Cargando inventario…</p> : error ? <p className="empty-state">Actualiza para volver a consultar las existencias.</p> : vista === 'existencias' ? <>
          <div className="table-wrap"><table><thead><tr><th>Artículo</th><th>Bodega</th><th>Existencia física</th><th>Comprometido</th><th>Disponible</th><th>Unidad</th></tr></thead><tbody>{rows.map(x => <tr key={`${x.articuloId}-${x.bodegaId}`}><td><strong>{x.codigo}</strong>{x.articulo}</td><td>{x.bodega}</td><td className="quantity-cell">{cantidadTexto(x.cantidad)}</td><td>{cantidadTexto(x.comprometido??0)}</td><td>{cantidadTexto(x.disponible??x.cantidad)}</td><td>{x.unidad}</td></tr>)}</tbody></table></div>
          {!rows.length && <p className="empty-state">No hay artículos asignados a estas bodegas. Crea los catálogos o registra una entrada.</p>}
          <p className="form-help">Cantidades en la unidad base de cada artículo. No se suman unidades de artículos diferentes.</p>
        </> : <>
          <p className="form-help">{sinCerosDecimales(historial.total)} movimientos registrados · Del más reciente al más antiguo</p>
          <div className="movement-history">{historial.items.map(x => <article key={x.id} className="movement-card"><div className="list-heading"><strong>#{x.numero} · {x.esAjuste ? 'Ajuste · ' : ''}{x.tipo}</strong><time dateTime={x.fecha}>{new Date(x.fecha).toLocaleString('es-GT')}</time></div><h2>{x.codigo} · {x.articulo}</h2><p><strong>{cantidadTexto(x.cantidad)} {x.unidad}</strong> · {x.origen ?? 'Entrada'} → {x.destino ?? 'Salida'}</p><p>{x.motivo}</p>{x.referencia && <p>Referencia: {x.referencia}</p>}<small>Registrado por {x.usuario}</small><p className="form-help">Saldo al confirmar: {x.origen && `${x.origen}: ${cantidadTexto(x.saldoOrigen ?? 0)}`} {x.origen && x.destino && ' · '} {x.destino && `${x.destino}: ${cantidadTexto(x.saldoDestino ?? 0)}`}</p></article>)}</div>
          {!historial.items.length && <p className="empty-state">Aún no hay movimientos para estos filtros.</p>}
          <div className="movement-pagination"><button disabled={pagina <= 1} onClick={() => { setCargando(true); setPagina(p => p - 1) }}>Anterior</button><span>Página {pagina} de {Math.max(1, Math.ceil(historial.total / 50))}</span><button disabled={pagina * 50 >= historial.total} onClick={() => { setCargando(true); setPagina(p => p + 1) }}>Siguiente</button></div>
        </>}
      </section>
      {ajustes && puede('inventario.ajustes.crear') && <AjusteForm base={base} opciones={opciones} existencias={existencias} deshabilitado={cargando || !!error} registrado={actualizar} />}
      {!ajustes && puede('inventario.movimientos.crear') && <MovimientoForm base={base} opciones={opciones} existencias={existencias} deshabilitado={cargando || !!error} registrado={actualizar} />}
    </div>
  </main>
}

function MovimientoForm({ base, opciones, existencias, deshabilitado, registrado }: { base: string; opciones: Opciones; existencias: Existencia[]; deshabilitado: boolean; registrado: () => void }) {
  const [tipo, setTipo] = useState('Entrada'); const [articuloId, setArticuloId] = useState('')
  const [origen, setOrigen] = useState(''); const [destino, setDestino] = useState('')
  const [cantidad, setCantidad] = useState(''); const [motivo, setMotivo] = useState(''); const [referencia, setReferencia] = useState('')
  const [solicitudId, setSolicitudId] = useState(() => nuevoId())
  const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [success, setSuccess] = useState('')
  const articulo = opciones.articulos.find(x => x.id === articuloId)
  const saldo = existencias.find(x => x.articuloId === articuloId && x.bodegaId === origen)?.disponible ?? 0
  return <ModalFormulario titulo="Registrar movimiento" inicialmenteAbierto={false}><form className="empresa-form movement-form" onSubmit={async e => {
    e.preventDefault(); if (busy) return; setError(''); setSuccess('')
    if (!articulo) { setError('Selecciona un artículo.');  return; } const cantidadValida = articulo.permiteDecimales ? /^\d+(\.\d{1,4})?$/.test(cantidad) : /^\d+$/.test(cantidad); if (!cantidadValida || Number(cantidad) <= 0) { setError( articulo.permiteDecimales  ? 'Ingresa una cantidad positiva con un máximo de 4 decimales.' : `La unidad ${articulo.unidad} solo permite cantidades enteras.` ); return;}
    if (tipo === 'Traslado' && origen === destino) { setError('El origen y el destino deben ser bodegas diferentes.'); return }
    setBusy(true)
    try {
      const result = await request<{ numero: number }>(base, { method: 'POST', body: JSON.stringify({ usarUltimoCosto: tipo === "Entrada", costo: null, solicitudId, tipo, articuloId, bodegaOrigenId: tipo === 'Entrada' ? null : origen, bodegaDestinoId: tipo === 'Salida' ? null : destino, cantidad: Number(cantidad), motivo: motivo.trim(), referencia: referencia.trim() }) })
      setSuccess(`Movimiento #${result.numero} registrado. Las existencias fueron actualizadas.`); setCantidad(''); setMotivo(''); setReferencia(''); setSolicitudId(nuevoId()); registrado()
    } catch (e) { setError(mensaje(e)) } finally { setBusy(false) }
  }}>
    <h2>Registrar movimiento</h2><p className="form-help">Un artículo por movimiento. Las cantidades se confirman al registrar.</p>
    <fieldset disabled={busy || deshabilitado}>
      <label>Operación<select value={tipo} onChange={e => { setTipo(e.target.value); setError(''); setSuccess('') }}><option>Entrada</option><option>Salida</option><option>Traslado</option></select></label>
      <label>Artículo<select required value={articuloId} onChange={e => { setArticuloId(e.target.value); setCantidad(''); setError(''); setSuccess(''); const b = opciones.articulos.find(x => x.id === e.target.value) ?.bodegaPredeterminadaId ?? ''; setOrigen(b); setDestino(tipo === 'Entrada' ? b : ''); }} > <option value="">Selecciona un artículo</option> {opciones.articulos .filter(x => x.activo && x.tipoProducto) .map(x => ( <option key={x.id} value={x.id}> {x.codigo} · {x.nombre} </option> ))}</select></label>
      {tipo !== 'Entrada' && <label>Bodega de origen<select required value={origen} onChange={e => setOrigen(e.target.value)}><option value="">Selecciona una bodega</option>{opciones.bodegas.filter(x => x.activo).map(x => <option key={x.id} value={x.id}>{x.nombre}</option>)}</select></label>}
      {tipo !== 'Salida' && <label>Bodega de destino<select required value={destino} onChange={e => setDestino(e.target.value)}><option value="">Selecciona una bodega</option>{opciones.bodegas.filter(x => x.activo && (tipo !== 'Traslado' || x.id !== origen)).map(x => <option key={x.id} value={x.id}>{x.nombre}</option>)}</select></label>}
      {tipo !== 'Entrada' && articuloId && origen && <p className="stock-hint">Disponible en origen: <strong>{cantidadTexto(saldo)} {articulo?.unidad}</strong></p>}
      <label>Cantidad {articulo && `(${articulo.unidad})`} <input required type="number" min={articulo?.permiteDecimales ? '0.0001' : '1'} max="999999999.9999" step={articulo?.permiteDecimales ? '0.0001' : '1'} value={cantidad}onChange={e => { setCantidad(e.target.value); setError(''); }}/> {articulo && ( <small>  {articulo.permiteDecimales ? 'Esta unidad permite cantidades con un máximo de 4 decimales.'  : 'Esta unidad solo permite cantidades enteras.'}  </small> )}</label>
      {tipo === 'Entrada'&&articulo&&<><label>Último costo unitario registrado GTQ<input readOnly value={articulo.ultimoCostoGTQ==null?'':sinCerosDecimales(articulo.ultimoCostoGTQ)} placeholder="Sin costo registrado"/></label><p className="form-help">El costo se toma automáticamente del último registro o corrección, incluso si ya no hay existencias. Al guardar se consulta nuevamente el costo vigente.</p>{articulo.ultimoCostoGTQ==null&&<p className="message error" role="alert">Registra primero el costo inicial del artículo en Costos y valoración.</p>}</>}
      <label>Motivo<textarea required maxLength={300} rows={3} placeholder="Ej. Carga inicial, ajuste por conteo o traslado a tienda" value={motivo} onChange={e => setMotivo(e.target.value)} /></label>
      <label>Referencia (opcional)<input maxLength={100} placeholder="Documento o movimiento relacionado" value={referencia} onChange={e => setReferencia(e.target.value)} /></label>
      <p className="form-help">El movimiento confirmado se conserva en el historial. Para corregirlo, registra un movimiento compensatorio e indica la referencia.</p>
      <button className="primary-button" disabled={tipo==='Entrada'&&!!articulo&&articulo.ultimoCostoGTQ==null}>{busy ? 'Registrando…' : `Registrar ${tipo.toLocaleLowerCase()}`}</button>
    </fieldset>
    {error && <p role="alert" className="message error">{error}</p>}{success && <p role="status" className="message success">{success}</p>}
  </form></ModalFormulario>
}
