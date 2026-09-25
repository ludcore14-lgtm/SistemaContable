import { useEffect, useRef, useState } from 'react'
import { request } from '../../api/client'
export default function MonedaAsientoFields({ empresaId, fecha, moneda, tasa, fuente, onChange }: {
  empresaId: string; fecha: string; moneda: string; tasa: string; fuente: string;
  onChange: (moneda: string, tasa: string, fuente: string) => void
}) {
  const [mensaje, setMensaje] = useState('')
  const [busy, setBusy] = useState(false)
  const secuencia = useRef(0)
  useEffect(() => () => { secuencia.current++ }, [fecha, moneda])
  async function consultar() {
    const intento = ++secuencia.current; setBusy(true); setMensaje('')
    try {
      const d = await request<{ fecha: string; tipoCambio: number }>(`/api/empresas/${empresaId}/contabilidad-tipo-cambio`)
      if (intento !== secuencia.current) return
      if (d.fecha !== fecha) throw new Error('La tasa consultada no corresponde a la fecha del asiento. Ingresa la tasa documentada de esa fecha.')
      onChange('USD', String(d.tipoCambio), 'Banco de Guatemala')
      setMensaje(`Referencia Banguat del ${d.fecha}: GTQ ${d.tipoCambio} por USD.`)
    } catch(e) { if (intento === secuencia.current) setMensaje(e instanceof Error ? e.message : 'No se pudo consultar Banguat.') }
    finally { setBusy(false) }
  }
  return <section><h3>Moneda del documento</h3><label>Moneda<select value={moneda} disabled={busy} onChange={e => { setMensaje(''); onChange(e.target.value, e.target.value === 'GTQ' ? '1' : '', e.target.value === 'GTQ' ? 'Moneda base' : 'Documento') }}><option>GTQ</option><option>USD</option></select></label>
    {moneda === 'USD' && <><label>Tipo de cambio: GTQ por 1 USD<input required type="number" min="0.000001" max="9999.999999" step="0.000001" value={tasa} disabled={busy} onChange={e => { setMensaje(''); onChange('USD',e.target.value,'Documento') }} /></label>
      <label>Fuente de la tasa<input required maxLength={100} value={fuente} disabled={busy} onChange={e => onChange('USD',tasa,e.target.value)} /></label>
      <p>Fecha de la tasa: {fecha || 'Selecciona la fecha del asiento'}.</p><button type="button" disabled={busy || !fecha} onClick={() => void consultar()}>{busy ? 'Consultando…' : 'Usar referencia de Banguat de hoy'}</button>
      {mensaje && <p role="status">{mensaje}</p>}</>}
    <p className="form-help">Ingresa Debe y Haber en {moneda}. Se guardarán los importes originales y su conversión a GTQ con la tasa indicada; los libros contables se expresan en GTQ.</p>
  </section>
}
