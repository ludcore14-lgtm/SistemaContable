import { estadosFinancieros } from './estados'
import { importe } from '../asientos/importes'
import type { FiltroLibro } from './calculos'
import type { Asiento } from '../../api/asientos'
import type { Cuenta, TipoCuenta } from '../cuentas/types'
export default function EstadosFinancieros({ asientos, cuentas, filtro, tipo }: { asientos: Asiento[]; cuentas: Cuenta[]; filtro: FiltroLibro; tipo: 'general' | 'resultados' }) {
  let e: ReturnType<typeof estadosFinancieros>
  try { e = estadosFinancieros(asientos, cuentas, filtro) } catch (error) { return <p role="alert">{(error as Error).message}</p> }
  const general = tipo === 'general'
  const tipos: TipoCuenta[] = general ? ['Activo', 'Pasivo', 'Patrimonio'] : ['Ingreso', 'Costo', 'Gasto']
  const campo = general ? 'saldo' : 'movimiento'
  return <section><h3>{general ? 'Balance general' : 'Estado de resultados'}</h3><p>{general ? `Al ${filtro.hasta}. Incluye todo el historial vigente hasta esta fecha; la fecha Desde no limita los saldos.` : `Del ${filtro.desde} al ${filtro.hasta}. Movimientos netos registrados en cuentas de ingresos, costos y gastos.`} Importes en GTQ.</p>
    <div className="table-wrap"><table><thead><tr><th>Cuenta</th><th className="money">Importe Q</th></tr></thead><tbody>{tipos.flatMap(tipo => [<tr key={tipo}><th colSpan={2}>{tipo}</th></tr>, ...e.grupos[tipo].filter(c => c[campo] !== 0n).map(c => <tr key={c.cuenta.id}><td>{c.cuenta.codigo} — {c.cuenta.nombre}</td><td className="money">{importe(c[campo])}</td></tr>), <tr key={`${tipo}-total`}><th>Total {tipo}</th><td className="money">{importe(e.grupos[tipo].reduce((s, c) => s + c[campo], 0n))}</td></tr>])}</tbody><tfoot>{general ? <><tr><th>Resultado acumulado pendiente de traslado a patrimonio</th><td className="money">{importe(e.resultadoAcumulado)}</td></tr><tr><th>Pasivo + patrimonio + resultado acumulado</th><td className="money">{importe(e.pasivo + e.patrimonio + e.resultadoAcumulado)}</td></tr></> : <tr><th>{e.resultadoPeriodo < 0n ? 'Pérdida del período' : 'Resultado del período'}</th><td className="money">{importe(e.resultadoPeriodo)}</td></tr>}</tfoot></table></div>
    {general && <p role="status">Diferencia Activo − Pasivo − Patrimonio − Resultado acumulado: Q{importe(e.diferencia)}</p>}
    <p>Reporte de revisión basado en la clasificación actual del plan de cuentas. No genera ajustes ni asientos de cierre. Los asientos de cierre ya registrados afectan los saldos y movimientos mostrados.</p>
  </section>
}
