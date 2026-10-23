import {nuevoId} from '../../utils/identificadores'
import { sinCerosDecimales } from '../../utils/numeros'
import { useEffect, useRef, useState } from 'react'
import { request } from '../../api/client'
import { puede } from '../../api/sesion'
import CostoFields from './CostoFields'
import { costoInicial, costoJson } from './costo'
import { parseValoracion, textoValor as n } from './importesValoracion'

type Entrada = { id: string; numero: number; puedeCorregir: boolean }
type Correccion = {
  id: string; numero: number; movimientoNumero: number; correccionAnteriorId: string | null;
  cantidadEntrada: number; cantidadValorada: number; costoAnterior: string; costoNuevo: string;
  diferencia: string; valorAnterior: string; valorNuevo: string; promedioAnterior: string; promedioNuevo: string;
  monedaDocumento: string; costoDocumento: string; tipoCambio: string;
  motivo: string; referencia: string; usuarioNombre: string; createdAtUtc: string
}
type Historial = { total: number; items: Correccion[] }
export default function CorreccionesCostoPanel({ base, articulo, entradas, habilitado, onGuardando, onRegistrado }: {
  base: string; articulo: string; entradas: Entrada[]; habilitado: boolean;
  onGuardando: (v: boolean) => void; onRegistrado: () => void
}) {
  const [historial, setHistorial] = useState<Historial | null>(null)
  const [pagina, setPagina] = useState(1)
  const [errorHistorial, setErrorHistorial] = useState('')
  const [costo, setCosto] = useState(costoInicial)
  const [motivo, setMotivo] = useState('')
  const [referencia, setReferencia] = useState('')
  const [previa, setPrevia] = useState<Correccion | null>(null)
  const [error, setError] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [confirmado, setConfirmado] = useState(false)
  const solicitud = useRef(nuevoId())
  const guardando = useRef(false)
  const entrada = entradas.find(e => e.puedeCorregir)
  const url = base + '/correcciones'
  useEffect(() => {
    const c = new AbortController()
    request<Historial>(`${url}?articuloId=${articulo}&pagina=${pagina}`, { signal: c.signal }, parseValoracion<Historial>)
      .then(d => { if (!c.signal.aborted) { setHistorial(d); setErrorHistorial('') } })
      .catch(e => { if (!c.signal.aborted) setErrorHistorial(e.message) })
    return () => c.abort()
  }, [url, articulo, pagina])
  function editar() { setPrevia(null); setConfirmado(false); setError(''); solicitud.current = nuevoId() }
  async function procesar(confirmar: boolean) {
    if (!entrada || guardando.current || (confirmar && (!previa || !confirmado))) return
    guardando.current = true; setOcupado(true); onGuardando(true); setError('')
    try {
      const body = { solicitudId: solicitud.current, movimientoId: entrada.id, costo: costoJson(costo), motivo, referencia,
        cantidadEsperada: previa?.cantidadValorada, valorEsperado: previa?.valorAnterior, correccionAnteriorId: previa?.correccionAnteriorId }
      const resultado = await request<Correccion>(url + (confirmar ? '' : '/vista-previa'), { method: 'POST', body: JSON.stringify(body) }, parseValoracion<Correccion>)
      if (confirmar) onRegistrado()
      else { setPrevia(resultado); setConfirmado(false) }
    } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo procesar la corrección.') }
    finally { guardando.current = false; setOcupado(false); onGuardando(false) }
  }
  return <section><h2>Correcciones de costos</h2>
    <p>La entrada original se conserva. Cada corrección cambia únicamente su valor y el promedio actual, sin modificar las cantidades ni generar asientos contables.</p>
    {puede('inventario.costos.corregir') && (entrada && habilitado ? <form className="movement-form" onSubmit={e => { e.preventDefault(); void procesar(false) }}>
      <h3>Corregir entrada #{entrada.numero}</h3>
      <p>Solo se admite la última entrada del artículo, sin movimientos posteriores. Indica el costo correcto de esa entrada, no el promedio deseado para todo el inventario.</p>
      <fieldset disabled={ocupado}>
        <CostoFields value={costo} onChange={v => { editar(); setCosto(v) }} />
        <label>Motivo de la corrección<textarea required maxLength={300} value={motivo} onChange={e => { editar(); setMotivo(e.target.value) }} /></label>
        <label>Referencia del documento<input maxLength={100} value={referencia} onChange={e => { editar(); setReferencia(e.target.value) }} /></label>
        <button type="submit" disabled={ocupado}>{ocupado ? 'Procesando…' : 'Revisar efecto de la corrección'}</button>
        {previa && <div className="empresa-list"><h3>Vista previa</h3>
          <p>Cantidad de la entrada: {n(previa.cantidadEntrada,4)}. Existencia total: {n(previa.cantidadValorada,4)} (sin cambios).</p>
          <p>Costo de la entrada: GTQ {n(previa.costoAnterior)} → GTQ {n(previa.costoNuevo)}.</p>
          <p>Diferencia de valor: <strong>GTQ {n(previa.diferencia,8)}</strong>.</p>
          <p>Valor total: GTQ {n(previa.valorAnterior,8)} → GTQ {n(previa.valorNuevo,8)}.</p>
          <p>Costo promedio: GTQ {n(previa.promedioAnterior)} → GTQ {n(previa.promedioNuevo)}.</p>
          <label className="checkbox"><input type="checkbox" checked={confirmado} onChange={e => setConfirmado(e.target.checked)} />Confirmo el costo documentado y el efecto de esta corrección.</label>
          <button type="button" className="primary-button" disabled={!confirmado || ocupado} onClick={() => void procesar(true)}>Registrar corrección de costo</button>
          <p className="form-help">Si se interrumpe la conexión, reintenta con estos mismos datos. Si cambió la valoración, revisa nuevamente el efecto.</p>
        </div>}
      </fieldset>
    </form> : <p className="form-help">No hay una entrada corregible en esta página. La entrada debe ser el último movimiento del artículo y la valoración debe estar conciliada. Las entradas con movimientos posteriores requieren revisión adicional.</p>)}
    {error && <p role="alert" className="message error">{error}</p>}
    {errorHistorial && <p role="alert" className="message error">{errorHistorial}</p>}
    {historial && <><div className="table-wrap"><table><thead><tr><th>Corrección / Entrada</th><th>Costo GTQ anterior → nuevo</th><th>Diferencia GTQ</th><th>Valor total GTQ anterior → nuevo</th><th>Auditoría</th></tr></thead><tbody>
      {historial.items.map(c => <tr key={c.id}><td>Corrección #{c.numero}<br />Entrada #{c.movimientoNumero}<br />{new Date(c.createdAtUtc).toLocaleString('es-GT', { timeZone: 'America/Guatemala' })}</td><td>{n(c.costoAnterior)} → {n(c.costoNuevo)}</td><td>{n(c.diferencia,8)}</td><td>{n(c.valorAnterior,8)} → {n(c.valorNuevo,8)}</td><td>{c.monedaDocumento} {n(c.costoDocumento)} · TC {n(c.tipoCambio,6)}<br />{c.motivo}<br />{c.referencia}<br />{c.usuarioNombre}</td></tr>)}
    </tbody></table></div>{!historial.items.length && <p>Todavía no hay correcciones de costos.</p>}
    <div className="movement-pagination"><button disabled={pagina <= 1 || ocupado} onClick={() => setPagina(p => p - 1)}>Correcciones anteriores</button><span>{sinCerosDecimales(historial.total)} correcciones · Página {pagina}</span><button disabled={pagina * 50 >= historial.total || ocupado} onClick={() => setPagina(p => p + 1)}>Más correcciones</button></div></>}
  </section>
}
