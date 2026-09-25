import { useEffect, useRef, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion } from '../../api/sesion'
import type { CostoForm } from './costo'
export default function CostoFields({ value, onChange }: { value: CostoForm; onChange: (c: CostoForm) => void }) {
  const [mensaje, setMensaje] = useState('')
  const [consultando, setConsultando] = useState(false)
  const [intento, setIntento] = useState(0)
  const actual = useRef({ value, onChange })
  useEffect(() => { actual.current = { value, onChange } }, [value, onChange])
  useEffect(() => {
    if (value.moneda !== 'USD') return
    const controller = new AbortController()
    request<{ tipoCambio: number; fecha: string }>(`/api/empresas/${obtenerSesion()?.empresaId}/inventario-tipo-cambio`, { signal: controller.signal })
      .then(d => { if (!controller.signal.aborted && actual.current.value.moneda === 'USD') {
        if (!actual.current.value.tipoCambio) {
          actual.current.onChange({ ...actual.current.value, tipoCambio: String(d.tipoCambio) })
          setMensaje(`Banco de Guatemala · ${d.fecha} · GTQ ${d.tipoCambio} por USD. Puedes reemplazarlo por la tasa documentada.`)
        } else setMensaje(`Banco de Guatemala · ${d.fecha}: GTQ ${d.tipoCambio} por USD. Se conservó la tasa que ingresaste.`)
      } })
      .catch(e => { if (!controller.signal.aborted) setMensaje(e.message) })
      .finally(() => { if (!controller.signal.aborted) setConsultando(false) })
    return () => controller.abort()
  }, [value.moneda, intento])
  return <><label>Moneda del costo<select value={value.moneda} onChange={e => { const moneda = e.target.value as 'GTQ' | 'USD'; setMensaje(''); setConsultando(moneda === 'USD'); onChange({ ...value, moneda, tipoCambio: moneda === 'GTQ' ? '1' : '' }) }}><option>GTQ</option><option>USD</option></select></label>
    <label>Costo unitario documentado<input required type="number" min="0" max="999999999.9999" step="0.0001" value={value.costoUnitario} onChange={e => onChange({ ...value, costoUnitario: e.target.value })} /></label>
    {value.moneda === 'USD' && <><label>Tipo de cambio: GTQ por 1 USD<input required type="number" min="0.000001" max="9999.999999" step="0.000001" value={value.tipoCambio} onChange={e => onChange({ ...value, tipoCambio: e.target.value })} /></label><button type="button" disabled={consultando} onClick={() => { setConsultando(true); setIntento(i => i + 1) }}>{consultando ? 'Consultando Banguat…' : 'Consultar tipo de cambio del día'}</button><small role="status">{mensaje}</small></>}
    <p className="form-help">Costos de hasta cuatro decimales. La conversión a GTQ se redondea a cuatro decimales. Se conserva la moneda original y la tasa utilizada.</p></>
}
