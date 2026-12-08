import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion } from '../../api/sesion'
import VentaDirectaForm from './VentaDirectaForm'
import FacturaPosModal, { type FacturaPos } from './FacturaPosModal'
import './puntoVenta.css'

export default function PuntoVentaPage() {
  const base = `/api/empresas/${obtenerSesion()?.empresaId}/facturacion-venta`
  const [regimen, setRegimen] = useState('')
  const [ocupada, setOcupada] = useState(false)
  const [resultado, setResultado] = useState('')
  const [factura, setFactura] = useState<FacturaPos | null>(null)
  const [ventaKey, setVentaKey] = useState(0)
  useEffect(() => {
    const c = new AbortController()
    request<{ regimenIva: string }>(base + '/opciones-pos', { signal: c.signal })
      .then(r => { if (!c.signal.aborted) setRegimen(r.regimenIva) })
      .catch(() => { if (!c.signal.aborted) setRegimen('General') })
    return () => c.abort()
  }, [base])
  return <main className="app-shell documento-operacion punto-venta-page">
    <header className="topbar"><div><p className="eyebrow">VENTAS · CAJA</p><h1>Punto de venta</h1><p>Agrega productos, registra al cliente desde caja y cobra la venta en una sola pantalla.</p></div></header>
    {resultado && <p role="status" className="message success">{resultado}</p>}
    {regimen && <VentaDirectaForm<FacturaPos> key={ventaKey} base={base} regimen={regimen} modoPuntoVenta ocupacion={setOcupada} registrada={r => { setFactura(r); setResultado(`Venta ${r.numero} registrada. La factura está pendiente de certificación FEL.`); setVentaKey(v=>v+1) }} pendienteRegistrada={()=>{setResultado('La venta quedó guardada en este dispositivo. Cuando haya conexión, abre Ventas pendientes para sincronizarla.');setVentaKey(v=>v+1)}} />}
    {ocupada && <p role="status">Registrando la venta de forma segura…</p>}
    {factura && <FacturaPosModal factura={factura} cerrar={() => setFactura(null)} />}
  </main>
}
