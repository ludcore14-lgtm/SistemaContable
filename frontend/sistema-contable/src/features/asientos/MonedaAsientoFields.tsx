import ReferenciaBanguat from '../../components/ReferenciaBanguat'
export default function MonedaAsientoFields({ empresaId, fecha, moneda, tasa, fuente, onChange }: {
  empresaId: string; fecha: string; moneda: string; tasa: string; fuente: string;
  onChange: (moneda: string, tasa: string, fuente: string) => void
}) {
  return <section><h3>Moneda del documento</h3><label>Moneda<select value={moneda} onChange={e => onChange(e.target.value, e.target.value === 'GTQ' ? '1' : '', e.target.value === 'GTQ' ? 'Moneda base' : 'Documento')}><option>GTQ</option><option>USD</option></select></label>
    {moneda === 'USD' && <><label>Tipo de cambio: GTQ por 1 USD<input required type="number" min="0.000001" max="9999.999999" step="0.000001" value={tasa} onChange={e => onChange('USD',e.target.value,'Documento')} /></label>
      <label>Fuente de la tasa<input required maxLength={100} value={fuente} onChange={e => onChange('USD',tasa,e.target.value)} /></label>
      <p>Fecha de la tasa: {fecha || 'Selecciona la fecha del asiento'}.</p><ReferenciaBanguat empresaId={empresaId} fecha={fecha} tasa={tasa} ruta="contabilidad-tipo-cambio" onChange={tipoCambio => onChange('USD', tipoCambio, 'Banco de Guatemala')} /></>}
    <p className="form-help">Ingresa Debe y Haber en {moneda}. Se guardarán los importes originales y su conversión a GTQ con la tasa indicada; los libros contables se expresan en GTQ.</p>
  </section>
}
