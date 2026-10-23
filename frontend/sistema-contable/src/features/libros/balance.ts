import { centavos } from '../asientos/importes.ts'
import { validarFechas } from './calculos.ts'
import type { FiltroLibro } from './calculos.ts'
import type { Asiento } from '../../api/asientos.ts'
export function balanceComprobacion(asientos: Asiento[], filtro: FiltroLibro) {
  const error = validarFechas(filtro.desde, filtro.hasta); if (error) throw new Error(error)
  const cuentas = new Map<string, { cuentaId: string; inicial: bigint; debe: bigint; haber: bigint; final: bigint }>()
  for (const a of asientos) {
    if (a.empresaId !== filtro.empresaId || a.anulado || a.fecha > filtro.hasta) continue
    for (const d of a.detalles) {
      let c = cuentas.get(d.cuentaContableId)
      if (!c) { c = { cuentaId: d.cuentaContableId, inicial: 0n, debe: 0n, haber: 0n, final: 0n }; cuentas.set(c.cuentaId, c) }
      const debe = centavos(d.debe), haber = centavos(d.haber)
      if (a.fecha < filtro.desde) c.inicial += debe - haber
      else { c.debe += debe; c.haber += haber }
      c.final = c.inicial + c.debe - c.haber
    }
  }
  const filas = [...cuentas.values()].filter(c => c.inicial !== 0n || c.debe !== 0n || c.haber !== 0n)
  const totales = filas.reduce((t, c) => ({ inicialDeudor: t.inicialDeudor + (c.inicial > 0n ? c.inicial : 0n), inicialAcreedor: t.inicialAcreedor + (c.inicial < 0n ? -c.inicial : 0n), debe: t.debe + c.debe, haber: t.haber + c.haber, finalDeudor: t.finalDeudor + (c.final > 0n ? c.final : 0n), finalAcreedor: t.finalAcreedor + (c.final < 0n ? -c.final : 0n) }), { inicialDeudor: 0n, inicialAcreedor: 0n, debe: 0n, haber: 0n, finalDeudor: 0n, finalAcreedor: 0n })
  return { filas, totales }
}
