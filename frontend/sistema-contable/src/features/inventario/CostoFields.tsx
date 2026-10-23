import { obtenerSesion } from '../../api/sesion'
import ReferenciaBanguat from '../../components/ReferenciaBanguat'
import type { CostoForm } from './costo'
export default function CostoFields({ value, onChange }: { value: CostoForm; onChange: (c: CostoForm) => void }) {
  const fecha = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Guatemala', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
  return <><label>Moneda del costo<select value={value.moneda} onChange={e => { const moneda = e.target.value as 'GTQ' | 'USD'; onChange({ ...value, moneda, tipoCambio: moneda === 'GTQ' ? '1' : '' }) }}><option>GTQ</option><option>USD</option></select></label>
    <label>Costo unitario documentado<input required type="number" min="0" max="999999999.9999" step="0.0001" value={value.costoUnitario} onChange={e => onChange({ ...value, costoUnitario: e.target.value })} /></label>
    {value.moneda === 'USD' && <><label>Tipo de cambio: GTQ por 1 USD<input required type="number" min="0.000001" max="9999.999999" step="0.000001" value={value.tipoCambio} onChange={e => onChange({ ...value, tipoCambio: e.target.value })} /></label><ReferenciaBanguat empresaId={obtenerSesion()!.empresaId} fecha={fecha} tasa={value.tipoCambio} onChange={tipoCambio => onChange({ ...value, tipoCambio })} /></>}
    <p className="form-help">Costos de hasta cuatro decimales. La conversión a GTQ se redondea a cuatro decimales. Se conserva la moneda original y la tasa utilizada.</p>
  </>
}
