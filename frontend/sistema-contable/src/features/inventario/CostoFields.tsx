import type { CostoForm } from './costo'
export default function CostoFields({ value, onChange }: { value: CostoForm; onChange: (c: CostoForm) => void }) {
  return <><label>Moneda del costo<select value={value.moneda} onChange={e => onChange({ ...value, moneda: e.target.value as 'GTQ' | 'USD', tipoCambio: e.target.value === 'GTQ' ? '1' : '' })}><option>GTQ</option><option>USD</option></select></label>
    <label>Costo unitario documentado<input required type="number" min="0" max="999999999.999999" step="0.000001" value={value.costoUnitario} onChange={e => onChange({ ...value, costoUnitario: e.target.value })} /></label>
    {value.moneda === 'USD' && <label>Tipo de cambio: GTQ por 1 USD<input required type="number" min="0.000001" max="9999.999999" step="0.000001" value={value.tipoCambio} onChange={e => onChange({ ...value, tipoCambio: e.target.value })} /><small>Usa el tipo de cambio documentado de la operación.</small></label>}
    <p className="form-help">La valoración se registra en GTQ. Se conserva la moneda original y el tipo de cambio utilizado. El costo unitario convertido se redondea a seis decimales.</p></>
}
