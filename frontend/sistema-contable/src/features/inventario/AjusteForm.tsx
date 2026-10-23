import {nuevoId} from '../../utils/identificadores'
import { useRef, useState } from 'react'
import CostoFields from './CostoFields'
import { costoInicial, costoJson } from './costo'
import { request } from '../../api/client'
import type { Opciones, Existencia } from './MovimientosPage'

const texto = (n: number) => n.toLocaleString('es-GT', { minimumFractionDigits: 0, maximumFractionDigits: 4 })
const unidades = (n: number) => Math.round(n * 10000)
export default function AjusteForm({ base, opciones, existencias, deshabilitado, registrado }: { base: string; opciones: Opciones; existencias: Existencia[]; deshabilitado: boolean; registrado: () => void }) {
  const [costo, setCosto] = useState(costoInicial)
  const [tipo, setTipo] = useState('fisico')
  const [articuloId, setArticulo] = useState(''); const [origen, setOrigen] = useState(''); const [destino, setDestino] = useState('')
  const [cantidad, setCantidad] = useState(''); const [motivo, setMotivo] = useState(''); const [referencia, setReferencia] = useState('')
  const [busy, setBusy] = useState(false); const guardando = useRef(false)
  const solicitud = useRef(nuevoId())
  const [error, setError] = useState(''); const [success, setSuccess] = useState('')
  const articulo = opciones.articulos.find(x => x.id === articuloId)
  const saldo = (bodega: string) => existencias.find(x => x.articuloId === articuloId && x.bodegaId === bodega)?.cantidad ?? 0
  const traslado = tipo === 'bodegas'
  const valor = Number(cantidad)
  const anterior = saldo(origen); const anteriorDestino = saldo(destino)
  const finalOrigen = traslado ? (unidades(anterior) - unidades(valor)) / 10000 : valor
  const finalDestino = (unidades(anteriorDestino) + unidades(valor)) / 10000
  const cantidadValida = /^\d+(\.\d{1,4})?$/.test(cantidad) && valor >= 0 && valor <= 999999999.9999
  return <form className="empresa-form movement-form" onSubmit={async e => {
    e.preventDefault(); if (guardando.current) return
    setError(''); setSuccess('')
    if (!articulo || !origen || (traslado && (!destino || origen === destino))) { setError('Selecciona el artículo y las bodegas; origen y destino deben ser diferentes.'); return }
    if (!cantidadValida || (traslado && valor <= 0)) { setError('Indica una cantidad válida con hasta cuatro decimales.'); return }
    if (!motivo.trim()) { setError('Indica el motivo del ajuste.'); return }
    if (finalOrigen < 0 || (traslado && finalDestino > 999999999.9999)) { setError('La corrección excede las existencias o el máximo permitido.'); return }
    if (!articulo.permiteDecimales && (!Number.isInteger(finalOrigen) || (traslado && !Number.isInteger(finalDestino)))) { setError(`La unidad ${articulo.unidad} requiere saldos finales enteros en cada bodega.`); return }
    if (!traslado && unidades(anterior) === unidades(valor)) { setError('La nueva existencia es igual a la actual.'); return }
    guardando.current = true; setBusy(true)
    try {
      const result = await request<{ numero: number }>(`${base}${traslado ? '/correccion-bodegas' : ''}`, { method: 'POST', body: JSON.stringify({ solicitudId: solicitud.current, articuloId, motivo: motivo.trim(), referencia: referencia.trim(), ...(traslado ? { bodegaOrigenId: origen, bodegaDestinoId: destino, cantidad: valor } : { bodegaId: origen, cantidadNueva: valor, costo: articulo.valoracionActiva && valor > anterior ? costoJson(costo) : null }) }) })
      setSuccess(`Ajuste #${result.numero} registrado. Consulta los saldos y el historial actualizados.`)
      solicitud.current = nuevoId(); setCantidad(''); setCosto(costoInicial); setMotivo(''); setReferencia(''); registrado()
    } catch (err) { setError(err instanceof Error ? err.message : 'No se pudo registrar el ajuste.') }
    finally { guardando.current = false; setBusy(false) }
  }}>
    <h2>Registrar ajuste</h2>
    <p className="form-help">Revisa los saldos finales antes de registrar. Cada ajuste conserva el usuario, el motivo y la referencia.</p>
    <fieldset disabled={busy || deshabilitado}>
      <label>Tipo de ajuste<select value={tipo} onChange={e => { setTipo(e.target.value); setCantidad(''); setError('') }}><option value="fisico">Ajuste físico por conteo</option><option value="bodegas">Corrección entre bodegas</option></select></label>
      <label>Artículo<select required value={articuloId} onChange={e => { setArticulo(e.target.value); setCosto(costoInicial); setCantidad(''); setOrigen(''); setDestino('') }}><option value="">Selecciona un artículo</option>{opciones.articulos.filter(x => x.activo && x.tipoProducto).map(x => <option key={x.id} value={x.id}>{x.codigo} · {x.nombre}</option>)}</select></label>
      <label>{traslado ? 'Bodega de origen' : 'Bodega'}<select required value={origen} onChange={e => setOrigen(e.target.value)}><option value="">Selecciona una bodega</option>{opciones.bodegas.filter(x => x.activo).map(x => <option key={x.id} value={x.id}>{x.nombre}</option>)}</select></label>
      {traslado && <label>Bodega de destino<select required value={destino} onChange={e => setDestino(e.target.value)}><option value="">Selecciona una bodega</option>{opciones.bodegas.filter(x => x.activo && x.id !== origen).map(x => <option key={x.id} value={x.id}>{x.nombre}</option>)}</select></label>}
      <label>{traslado ? 'Cantidad a corregir entre bodegas' : 'Nueva existencia según conteo'}<input required type="number" min={traslado ? '0.0001' : '0'} max="999999999.9999" step={traslado || articulo?.permiteDecimales ? '0.0001' : '1'} value={cantidad} onChange={e => setCantidad(e.target.value)} /></label>
      {articulo && !articulo.permiteDecimales && <p className="form-help">Esta unidad requiere existencias finales enteras. La corrección entre bodegas admite fracciones para corregir saldos heredados.</p>}
      {articulo && origen && <div className="stock-hint"><p>Existencia actual: <strong>{texto(anterior)}</strong></p>{cantidadValida && <p>Existencia final{traslado ? ' en origen' : ''}: <strong>{texto(finalOrigen)}</strong></p>}{traslado && destino && <><p>Destino actual: <strong>{texto(anteriorDestino)}</strong></p>{cantidadValida && <p>Destino final: <strong>{texto(finalDestino)}</strong></p>}<p>Total de ambas bodegas: <strong>{texto((unidades(anterior) + unidades(anteriorDestino)) / 10000)}</strong> · Se conserva</p></>}<small>Vista previa. El servidor valida los saldos vigentes al registrar.</small></div>}
      {!traslado && articulo?.valoracionActiva && valor > anterior && <CostoFields value={costo} onChange={setCosto} />}
      <label>Motivo<textarea required maxLength={300} rows={3} value={motivo} onChange={e => setMotivo(e.target.value)} /></label>
      <label>Referencia (opcional)<input maxLength={100} value={referencia} onChange={e => setReferencia(e.target.value)} /></label>
      <p className="form-help">Si se interrumpe la conexión, vuelve a intentar con los mismos datos para evitar duplicados.</p>
      <button className="primary-button">{busy ? 'Registrando…' : 'Registrar ajuste'}</button>
    </fieldset>
    {error && <p className="message error" role="alert">{error}</p>}{success && <p className="message success" role="status">{success}</p>}
  </form>
}
