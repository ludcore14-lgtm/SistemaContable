import {nuevoId} from '../../utils/identificadores'
import ModalFormulario from '../../components/ModalFormulario'
import ModalOperacion from '../../components/ModalOperacion'
import '../../components/documentosOperacion.css'
import { useEffect, useRef, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
import { parseConciliacion } from './importesConciliacion'
import { textoImporteMovimiento } from './importeMovimiento'
import ImportarExtracto from './ImportarExtracto'
import { textoValor as n } from '../inventario/importesValoracion'

type Movimiento = { id: string; fecha: string; referencia: string; concepto: string; importe: string }
type Grupo = { banco: string[]; libro: string[] }
type Documento = { libroSaldoInicial: string[]; movimientos: Movimiento[]; coincidencias: Grupo[]; motivosPendientes: Record<string, string> }
type Form = { id?: string; cuentaBancariaId: string; versionEsperada: number; desde: string; hasta: string; saldoInicial: string; saldoFinal: string; documento: Documento }
type Libro = { id: string; fecha: string; numero: number; concepto: string; referencia: string; importe: string }
type Reporte = { saldoLibro: string; saldoInicialLibro: string; saldoBanco: string; saldoAjustado: string; diferencia: string; diferenciaExtracto: string; pendientesBanco: Movimiento[]; pendientesLibro: Libro[]; libro: Libro[]; sinMotivo: number; puedeCerrar: boolean }
type Opciones = { continuidad: {cuentaBancariaId:string;hasta:string;saldoFinal:string;cerrada:boolean}[]; fecha: string; bancos: { id: string; alias: string; banco: string; moneda: string }[]; cuentas: { id: string; codigo: string; nombre: string }[] }
type Historial = { total: number; items: { id: string; banco: string; desde: string; hasta: string; cerrada: boolean; descartada: boolean; version: number }[] }
type Detalle = { id: string; cuentaBancariaId: string; desde: string; hasta: string; saldoInicial: string; saldoFinal: string; documento: Documento; version: number; cerrada: boolean; descartada: boolean; libroSinCambios: boolean; advertencia?: string; reporte: Reporte | null; reporteCierre?: Reporte; libro: Libro[]; eventos: { version: number; accion: string; motivo: string; usuario: string; createdAtUtc: string }[] }
type Vista = { ruta: string; datos: Record<string, unknown>; huella: string; reporte?: Reporte; cuenta?: string; banco?: string; alias?: string }
const vacio = (): Form => ({ cuentaBancariaId: '', versionEsperada: 0, desde: '', hasta: '', saldoInicial: '0', saldoFinal: '0', documento: { libroSaldoInicial: [], movimientos: [], coincidencias: [], motivosPendientes: {} } })

export default function ConciliacionesPage() {
  const [extractoAbierto,setExtractoAbierto]=useState(false)
  const base = `/api/empresas/${obtenerSesion()!.empresaId}/conciliaciones-bancarias`
  const [op, setOp] = useState<Opciones | null>(null), [hist, setHist] = useState<Historial>({ total: 0, items: [] }), [pagina, setPagina] = useState(1)
  const [form, setForm] = useState<Form>(vacio), [detalle, setDetalle] = useState<Detalle | null>(null), [vista, setVista] = useState<Vista | null>(null)
  const [banco, setBanco] = useState({ banco: '', alias: '', cuentaContableId: '' }), [motivo, setMotivo] = useState('')
  const [error, setError] = useState(''), [exito, setExito] = useState(''), [busy, setBusy] = useState(false), [dirty, setDirty] = useState(false)
  const claveLocal = `conciliacion-pendiente:${obtenerSesion()!.usuarioId}:${obtenerSesion()!.empresaId}`
  const [recuperable, setRecuperable] = useState<Form | null>(null)
  useEffect(() => {
    if (!dirty) return
    try { sessionStorage.setItem(claveLocal, JSON.stringify(form)) } catch { /* El guardado en servidor continúa disponible. */ }
  }, [form, dirty, claveLocal])
  const enviando = useRef(false)
  const [libroNuevo, setLibroNuevo] = useState<Libro[]>([])
  const [selBanco, setSelBanco] = useState<string[]>([]), [selLibro, setSelLibro] = useState<string[]>([])
  const bloqueado = busy || vista !== null
  useEffect(() => {
    const abort = new AbortController()
    Promise.all([request<Opciones>(base + '/opciones', { signal: abort.signal }, parseConciliacion), request<Historial>(base + `?pagina=${pagina}`, { signal: abort.signal }, parseConciliacion)])
      .then(([o, h]) => { if (!abort.signal.aborted) { setOp(o); setHist(h) } }).catch(e => { if (!abort.signal.aborted) setError(e.message) })
    return () => abort.abort()
  }, [base, pagina])
  async function cargar(id: string) {
    const d = await request<Detalle>(base + '/' + id, {}, parseConciliacion)
    setRecuperable(null)
    try {
      const raw = sessionStorage.getItem(claveLocal)
      const local = raw ? JSON.parse(raw) as Form : null
      if (local?.id === d.id && local.versionEsperada === d.version && !d.cerrada && !d.descartada) setRecuperable(local)
    } catch { /* Copia local no disponible. */ }
    setLibroNuevo([]); setDetalle(d); setForm({ id: d.id, cuentaBancariaId: d.cuentaBancariaId, versionEsperada: d.version, desde: d.desde, hasta: d.hasta, saldoInicial: d.saldoInicial, saldoFinal: d.saldoFinal, documento: d.documento }); setDirty(false); setSelBanco([]); setSelLibro([])
  }
  async function abrir(id: string) { setBusy(true); setError(''); try { await cargar(id) } catch (e) { setError((e as Error).message) } finally { setBusy(false) } }
  function editar(p: Partial<Form>) { setForm(f => ({ ...f, ...p })); setDirty(true); setExito('') }
  function documento(d: Documento) { editar({ documento: d }) }
  function fila(id: string, p: Partial<Movimiento>) { documento({ ...form.documento, movimientos: form.documento.movimientos.map(m => m.id === id ? { ...m, ...p } : m) }) }
  async function revisar(ruta: string, datos: Record<string, unknown>) {
    if (enviando.current) return
    enviando.current = true; setBusy(true); setError(''); setExito('')
    try { const payload = { ...datos, solicitudId: nuevoId() }; const r = await request<Omit<Vista, 'ruta' | 'datos'>>(base + ruta + '/vista-previa', { method: 'POST', body: JSON.stringify(payload) }, parseConciliacion); setVista({ ...r, ruta, datos: payload }) }
    catch (e) { setError((e as Error).message) } finally { enviando.current = false; setBusy(false) }
  }
  async function confirmar() {
    if (!vista || enviando.current) return
    enviando.current = true; setBusy(true); setError('')
    try {
      const r = await request<{ id: string }>(base + vista.ruta, { method: 'POST', body: JSON.stringify({ ...vista.datos, huellaEsperada: vista.huella }) })
      const ruta = vista.ruta; if (ruta !== '/bancos') { try { sessionStorage.removeItem(claveLocal) } catch { /* Sin almacenamiento local. */ } setRecuperable(null) }; setVista(null); setExito('Operación guardada correctamente.')
      try {
        const [o, h] = await Promise.all([request<Opciones>(base + '/opciones', {}, parseConciliacion), request<Historial>(base + `?pagina=${pagina}`, {}, parseConciliacion)])
        setOp(o); setHist(h); if (ruta !== '/bancos') await cargar(r.id); else setBanco({ banco: '', alias: '', cuentaContableId: '' })
      } catch (e) { setError('La operación se guardó, pero la consulta no se actualizó: ' + (e as Error).message) }
    } catch (e) { setError((e as Error).message) } finally { enviando.current = false; setBusy(false) }
  }
  const anterior=op?.continuidad.find(c=>c.cuentaBancariaId===form.cuentaBancariaId)
  const aperturaAutomatica=!form.id&&!!anterior?.cerrada
  function seleccionarBanco(id:string){
    const ultimo=op?.continuidad.find(c=>c.cuentaBancariaId===id)
    let desde=''
    if(ultimo?.cerrada){const fecha=new Date(ultimo.hasta+'T12:00:00Z');fecha.setUTCDate(fecha.getUTCDate()+1);desde=fecha.toISOString().slice(0,10)}
    editar({cuentaBancariaId:id,desde,hasta:op?.fecha??'',saldoInicial:ultimo?.cerrada?ultimo.saldoFinal:'0'})
  }
  const reporte = detalle?.reporte
  const libro = reporte?.libro ?? detalle?.libro ?? libroNuevo
  const usadosBanco = new Set(form.documento.coincidencias.flatMap(g => g.banco)), usadosLibro = new Set([...form.documento.coincidencias.flatMap(g => g.libro), ...form.documento.libroSaldoInicial])
  const cambiarSeleccion = (ids: string[], id: string, checked: boolean) => checked ? [...ids, id] : ids.filter(x => x !== id)
  return <main className="app-shell documento-operacion"><h1>Conciliaciones bancarias</h1><p>Ingreso manual en GTQ. Compara el extracto con el libro; esta pantalla no crea asientos ni realiza transferencias.</p>
    {recuperable && <section><p>Hay cambios sin confirmar de este borrador en esta pestaña.</p><button onClick={() => { setForm(recuperable); setDirty(true); setRecuperable(null) }}>Recuperar cambios pendientes</button><button onClick={() => { sessionStorage.removeItem(claveLocal); setRecuperable(null) }}>Descartar copia local</button></section>}
    {error && <p role="alert">{error}</p>}{exito && <p role="status">{exito}</p>}
    {puede('contabilidad.bancos.administrar') && <section><h2>Vincular cuenta bancaria</h2><p>Usa una cuenta contable exclusiva para este banco. Sus movimientos históricos deben pertenecer al mismo banco.</p><ModalFormulario titulo="Vincular cuenta bancaria" inicialmenteAbierto={false}><form onSubmit={e => { e.preventDefault(); void revisar('/bancos', banco) }}><fieldset disabled={bloqueado}>
      <label>Banco<input required maxLength={100} value={banco.banco} onChange={e => setBanco(b => ({ ...b, banco: e.target.value }))} /></label><label>Alias de la cuenta<input required maxLength={100} value={banco.alias} onChange={e => setBanco(b => ({ ...b, alias: e.target.value }))} /></label>
      <label>Cuenta contable GTQ<select required value={banco.cuentaContableId} onChange={e => setBanco(b => ({ ...b, cuentaContableId: e.target.value }))}><option value="">Seleccionar</option>{op?.cuentas.map(c => <option key={c.id} value={c.id}>{c.codigo} · {c.nombre}</option>)}</select></label><button>Revisar cuenta bancaria</button>
    </fieldset>{error&&<p role="alert" className="message error">{error}</p>}{exito&&<p role="status">{exito}</p>}</form></ModalFormulario></section>}
    <section><h2>Historial</h2><button disabled={bloqueado || !puede('contabilidad.conciliaciones.editar')} onClick={() => { setDetalle(null); setLibroNuevo([]); setForm(vacio()); setDirty(false); setSelBanco([]); setSelLibro([]); setError(''); setExito(''); setExtractoAbierto(true) }}>Nueva conciliación</button>
      <table><thead><tr><th>Banco</th><th>Rango</th><th>Estado</th><th></th></tr></thead><tbody>{hist.items.map(c => <tr key={c.id}><td>{c.banco}</td><td>{c.desde} / {c.hasta}</td><td>{c.descartada ? 'Descartada' : c.cerrada ? 'Cerrada · abrir para verificar integridad' : 'Borrador'}</td><td><button disabled={bloqueado} onClick={() => void abrir(c.id)}>Abrir</button></td></tr>)}</tbody></table>
      <button disabled={bloqueado || pagina === 1} onClick={() => setPagina(p => p - 1)}>Anterior</button><button disabled={bloqueado || pagina * 50 >= Number(hist.total)} onClick={() => setPagina(p => p + 1)}>Siguiente</button>
    </section>
    {detalle?.cerrada && !detalle.libroSinCambios && <p role="alert">El libro cambió después del cierre. La conciliación requiere revisión; el reporte original se conserva.</p>}{detalle?.advertencia && <p role="alert">{detalle.advertencia}</p>}
    {(detalle || puede('contabilidad.conciliaciones.editar')) && <section><h2>{detalle?.cerrada ? 'Conciliación cerrada' : 'Extracto bancario'}</h2><button onClick={()=>setExtractoAbierto(true)}>Abrir extracto bancario</button>{extractoAbierto&&<ModalOperacion titulo="Extracto bancario" cerrar={()=>setExtractoAbierto(false)}><form onSubmit={e => { e.preventDefault(); void revisar('/guardar', { ...form, accion: 'Guardar', motivo: '' }) }}><fieldset disabled={bloqueado || detalle?.descartada || detalle?.cerrada || !puede('contabilidad.conciliaciones.editar')}>
      <label>Cuenta bancaria<select required disabled={!!form.id} value={form.cuentaBancariaId} onChange={e => seleccionarBanco(e.target.value)}><option value="">Seleccionar</option>{op?.bancos.map(b => <option key={b.id} value={b.id}>{b.banco} · {b.alias} · {b.moneda}</option>)}</select></label>
      <label>Desde<input readOnly={aperturaAutomatica} required type="date" max={op?.fecha} value={form.desde} onChange={e => editar({ desde: e.target.value })} /></label><label>Hasta<input required type="date" min={form.desde} max={op?.fecha} value={form.hasta} onChange={e => editar({ hasta: e.target.value })} /></label>
      <label>Saldo inicial del extracto GTQ<input readOnly={aperturaAutomatica} required type="number" step="0.01" value={form.saldoInicial} onChange={e => editar({ saldoInicial: e.target.value })} /></label><label>Saldo final del extracto GTQ<input required type="number" step="0.01" value={form.saldoFinal} onChange={e => editar({ saldoFinal: e.target.value })} /></label>
      {aperturaAutomatica?<p>Inicio y saldo inicial completados automáticamente desde el último extracto cerrado ({anterior?.hasta}).</p>:<p>Primer extracto: indica la fecha de inicio y el saldo que muestra el banco al comenzar ese período. No necesariamente es cero.</p>}
      {!form.id&&anterior&&!anterior.cerrada&&<p role="alert">Este banco tiene un borrador pendiente. Abre ese borrador desde el Historial antes de crear otro extracto.</p>}
      <p>Saldo final: copia el saldo bancario al terminar el período. Debe coincidir con saldo inicial más entradas menos salidas; no es el importe del depósito.</p>
      <p>Entradas positivas; salidas negativas. No confundas los términos débito/crédito del banco con el Debe/Haber del libro.</p>
      {form.documento.movimientos.map(m => <div key={m.id}><label>Fecha del movimiento<input required type="date" min={form.desde} max={form.hasta} value={m.fecha} onChange={e => fila(m.id, { fecha: e.target.value })} /></label><label>Referencia<input placeholder="Número de operación o comprobante del banco" maxLength={100} value={m.referencia} onChange={e => fila(m.id, { referencia: e.target.value })} /></label><p>Referencia: usa el identificador que aparece en el extracto del banco para este movimiento. En una prueba simulada puedes usar LT-000001.</p><label>Concepto<input required maxLength={300} value={m.concepto} onChange={e => fila(m.id, { concepto: e.target.value })} /></label><label>Importe GTQ<input required type="number" step="0.01" value={m.importe} onChange={e => fila(m.id, { importe: e.target.value })} /></label><button type="button" disabled={usadosBanco.has(m.id)} onClick={() => documento({ ...form.documento, movimientos: form.documento.movimientos.filter(x => x.id !== m.id) })}>Quitar movimiento</button></div>)}
      <button type="button" disabled={form.documento.movimientos.length >= 1000} onClick={() => documento({ ...form.documento, movimientos: [...form.documento.movimientos, { id: nuevoId(), fecha: form.desde, referencia: '', concepto: '', importe: '' }] })}>Agregar movimiento</button><button type="button" disabled={!form.cuentaBancariaId || !form.hasta} onClick={async () => { setBusy(true); setError(''); try { setLibroNuevo(await request<Libro[]>(base + `/libro?bancoId=${form.cuentaBancariaId}&hasta=${form.hasta}${form.id ? '&id=' + form.id : ''}`, {}, parseConciliacion)) } catch (e) { setError((e as Error).message) } finally { setBusy(false) } }}>Consultar libro</button><button>Revisar y guardar borrador</button>
    </fieldset>{error&&<p role="alert" className="message error">{error}</p>}{exito&&<p role="status">{exito}</p>}</form></ModalOperacion>}</section>}
    {puede('contabilidad.conciliaciones.editar') && !detalle?.cerrada && !detalle?.descartada && <ImportarExtracto key={form.id ?? 'nuevo'} desde={form.desde} hasta={form.hasta} existentes={form.documento.movimientos} disabled={bloqueado} agregar={filas => documento({ ...form.documento, movimientos: [...form.documento.movimientos, ...filas.map(f => ({ ...f, id: nuevoId() }))] })} />}
    {(detalle || libroNuevo.length > 0) && <section><h2>Relacionar movimientos</h2><p>Las agrupaciones deben sumar lo mismo. Guarda los cambios para actualizar saldos y pendientes.</p><fieldset disabled={bloqueado || detalle?.descartada || detalle?.cerrada || !puede('contabilidad.conciliaciones.editar')}>
      <h3>Banco</h3>{form.documento.movimientos.map(m => <label key={m.id}><input type="checkbox" disabled={usadosBanco.has(m.id)} checked={selBanco.includes(m.id)} onChange={e => setSelBanco(s => cambiarSeleccion(s, m.id, e.target.checked))} />{m.fecha} · {m.referencia} · {m.concepto} · {textoImporteMovimiento(m.importe)} {usadosBanco.has(m.id) && '· relacionado'}</label>)}
      <h3>Libro y pendientes anteriores</h3>{(libroNuevo.length ? libroNuevo : libro).map(l => <div key={l.id}><label><input type="checkbox" disabled={usadosLibro.has(l.id)} checked={selLibro.includes(l.id)} onChange={e => setSelLibro(s => cambiarSeleccion(s, l.id, e.target.checked))} />{l.fecha} · asiento #{l.numero} · {l.concepto} · Q{n(l.importe, 2)} {usadosLibro.has(l.id) && '· relacionado'}</label>{!usadosLibro.has(l.id) && <label>Motivo del pendiente<input maxLength={300} value={form.documento.motivosPendientes[l.id] ?? ''} onChange={e => documento({ ...form.documento, motivosPendientes: { ...form.documento.motivosPendientes, [l.id]: e.target.value } })} /></label>}</div>)}
      <p>En el primer extracto, identifica las líneas anteriores que ya sustentan el saldo inicial del banco. Esta decisión requiere respaldo; no supone que todo el historial anterior esté conciliado.</p><button disabled={!selLibro.length || selBanco.length > 0} onClick={() => { documento({ ...form.documento, libroSaldoInicial: [...form.documento.libroSaldoInicial, ...selLibro] }); setSelLibro([]) }}>Reconocer selección como saldo inicial</button><button disabled={!form.documento.libroSaldoInicial.length} onClick={() => documento({ ...form.documento, libroSaldoInicial: [] })}>Retirar reconocimiento inicial</button><p>Líneas reconocidas al inicio: {form.documento.libroSaldoInicial.length}</p>
      <button disabled={!selBanco.length || !selLibro.length} onClick={() => { documento({ ...form.documento, coincidencias: [...form.documento.coincidencias, { banco: selBanco, libro: selLibro }] }); setSelBanco([]); setSelLibro([]) }}>Relacionar selección</button>
      {form.documento.coincidencias.map((g, i) => <p key={i}>Grupo {i + 1}: {g.banco.length} del banco / {g.libro.length} del libro <button onClick={() => documento({ ...form.documento, coincidencias: form.documento.coincidencias.filter((_, j) => j !== i) })}>Retirar coincidencia</button></p>)}
    </fieldset>{!detalle?.cerrada&&!detalle?.descartada&&puede('contabilidad.conciliaciones.editar')&&<button disabled={bloqueado||!dirty} onClick={()=>void revisar('/guardar',{...form,accion:'Guardar',motivo:''})}>Revisar y guardar motivos y relaciones</button>}</section>}
    {reporte && <section><h2>Resumen guardado</h2><p>Saldo inicial libro: Q{n(reporte.saldoInicialLibro, 2)} · Saldo libro al corte: Q{n(reporte.saldoLibro, 2)} · Saldo banco: Q{n(reporte.saldoBanco, 2)}</p><p>Banco ajustado por pendientes del libro: Q{n(reporte.saldoAjustado, 2)} · Diferencia: Q{n(reporte.diferencia, 2)}</p><p>Diferencia interna del extracto: Q{n(reporte.diferenciaExtracto, 2)} · Banco sin relacionar: {reporte.pendientesBanco.length} · Libro pendiente: {reporte.pendientesLibro.length} · Sin motivo guardado: {reporte.sinMotivo}</p>{dirty && <p>Hay cambios sin guardar; el resumen corresponde a la última versión guardada.</p>}</section>}
    {detalle&&!detalle.descartada&&!detalle.cerrada&&reporte&&<p role="status">{dirty?'Guarda los cambios antes de cerrar.':reporte.sinMotivo>0?`Falta guardar el motivo de ${reporte.sinMotivo} movimientos pendientes. Completa los campos Motivo del pendiente y pulsa Revisar y guardar motivos y relaciones.`:!reporte.puedeCerrar?'Revisa las diferencias y los movimientos bancarios sin relacionar antes del cierre.':'La conciliación está lista para revisar el cierre.'}</p>}
    {detalle && !detalle.descartada && !detalle.cerrada && puede('contabilidad.conciliaciones.cerrar') && <button disabled={bloqueado || dirty || !reporte?.puedeCerrar} onClick={() => void revisar('/cerrar', { ...form, accion: 'Cerrar', motivo: '' })}>Revisar cierre</button>}
    {detalle && !detalle.descartada && !detalle.cerrada && puede('contabilidad.conciliaciones.editar') && <section><h2>Descartar borrador</h2><label>Motivo<textarea disabled={bloqueado} maxLength={300} value={motivo} onChange={e => setMotivo(e.target.value)} /></label><button disabled={bloqueado || dirty || !motivo.trim()} onClick={() => void revisar('/descartar', { ...form, accion: 'Descartar', motivo })}>Revisar descarte</button><p>Se conserva el historial y se liberan las líneas relacionadas. No se borran asientos.</p></section>}
    {detalle?.cerrada && puede('contabilidad.conciliaciones.reabrir') && <section><h2>Reabrir</h2><label>Motivo<textarea disabled={bloqueado} required maxLength={300} value={motivo} onChange={e => setMotivo(e.target.value)} /></label><button disabled={bloqueado || !motivo.trim()} onClick={() => void revisar('/reabrir', { ...form, accion: 'Reabrir', motivo })}>Revisar reapertura</button></section>}
    {detalle?.cerrada && detalle.reporteCierre && <section><h2>Reporte original del cierre</h2><p>Libro Q{n(detalle.reporteCierre.saldoLibro, 2)} · Banco ajustado Q{n(detalle.reporteCierre.saldoAjustado, 2)} · Diferencia Q{n(detalle.reporteCierre.diferencia, 2)}</p></section>}
    {detalle && <section><h2>Auditoría</h2>{detalle.eventos.map(e => <p key={e.version}>Versión {e.version} · {e.accion} · {e.usuario} · {e.createdAtUtc} · {e.motivo}</p>)}</section>}
    {vista && <ModalOperacion titulo="Revisar y confirmar conciliación" cerrar={()=>{if(!busy)setVista(null)}}><section aria-label="Vista previa"><h2>Vista previa</h2>{vista.reporte ? <><p>Libro Q{n(vista.reporte.saldoLibro, 2)} · Banco Q{n(vista.reporte.saldoBanco, 2)} · Ajustado Q{n(vista.reporte.saldoAjustado, 2)}</p><p>Diferencia Q{n(vista.reporte.diferencia, 2)} · Diferencia del extracto Q{n(vista.reporte.diferenciaExtracto, 2)} · Banco pendiente {vista.reporte.pendientesBanco.length} · Libro pendiente {vista.reporte.pendientesLibro.length}</p></> : <p>{vista.banco} · {vista.alias} · {vista.cuenta}</p>}<p>No se generarán asientos ni transferencias.</p>{error&&<p role="alert" className="message error">{error}</p>}<button disabled={busy} onClick={() => void confirmar()}>Confirmar</button><button disabled={busy} onClick={() => setVista(null)}>Volver a revisar</button></section></ModalOperacion>}
  </main>
}
