import { balanceComprobacion } from './balance'
import { importe } from '../asientos/importes'
import type { FiltroLibro } from './calculos'
import type { Asiento } from '../../api/asientos'
import type { Cuenta } from '../cuentas/types'
export default function BalanceComprobacion({ asientos, cuentas, filtro }: { asientos: Asiento[]; cuentas: Cuenta[]; filtro: FiltroLibro }) {
  const b = balanceComprobacion(asientos, filtro), t = b.totales
  const catalogo = new Map(cuentas.map(c => [c.id, c]))
  const filas = [...b.filas].sort((a, b) => (catalogo.get(a.cuentaId)?.codigo ?? a.cuentaId).localeCompare(catalogo.get(b.cuentaId)?.codigo ?? b.cuentaId, 'es', { numeric: true }))
  const deudor = (v: bigint) => importe(v > 0n ? v : 0n), acreedor = (v: bigint) => importe(v < 0n ? -v : 0n)
  return <section><h3>Balance de comprobación</h3><p>Importes en GTQ. Saldos iniciales derivados de todo el historial vigente anterior al rango. Cada cuenta aparece por sus movimientos propios; no se suman nuevamente las cuentas padre. Incluye cuentas inactivas con saldo o movimientos.</p>
    <div className="table-wrap"><table><thead><tr><th>Cuenta</th><th>Inicial deudor</th><th>Inicial acreedor</th><th>Debe</th><th>Haber</th><th>Final deudor</th><th>Final acreedor</th></tr></thead><tbody>{filas.map(c => <tr key={c.cuentaId}><td>{catalogo.get(c.cuentaId)?.codigo} — {catalogo.get(c.cuentaId)?.nombre ?? `Cuenta no disponible (${c.cuentaId})`}</td><td>{deudor(c.inicial)}</td><td>{acreedor(c.inicial)}</td><td>{importe(c.debe)}</td><td>{importe(c.haber)}</td><td>{deudor(c.final)}</td><td>{acreedor(c.final)}</td></tr>)}</tbody><tfoot><tr><th>Totales Q</th>{[t.inicialDeudor, t.inicialAcreedor, t.debe, t.haber, t.finalDeudor, t.finalAcreedor].map((v, i) => <td key={i}>{importe(v)}</td>)}</tr></tfoot></table></div>
    <p role="status">Diferencia inicial: Q{importe(t.inicialDeudor - t.inicialAcreedor)} · Diferencia movimientos: Q{importe(t.debe - t.haber)} · Diferencia final: Q{importe(t.finalDeudor - t.finalAcreedor)}</p>{!filas.length && <p>Sin saldos ni movimientos para el rango.</p>}
  </section>
}
