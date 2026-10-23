import { balanceComprobacion } from './balance.ts'
import type { FiltroLibro } from './calculos.ts'
import type { Asiento } from '../../api/asientos.ts'
import type { Cuenta, TipoCuenta } from '../cuentas/types.ts'
export function estadosFinancieros(asientos: Asiento[], cuentas: Cuenta[], filtro: FiltroLibro) {
  const balance = balanceComprobacion(asientos, filtro)
  const catalogo = new Map(cuentas.filter(c => c.empresaId === filtro.empresaId).map(c => [c.id, c]))
  const grupos: Record<TipoCuenta, { cuenta: Cuenta; saldo: bigint; movimiento: bigint }[]> = { Activo: [], Pasivo: [], Patrimonio: [], Ingreso: [], Costo: [], Gasto: [] }
  for (const c of balance.filas) {
    const cuenta = catalogo.get(c.cuentaId)
    if (!cuenta || !(cuenta.tipo in grupos)) throw new Error('Hay cuentas con movimientos sin clasificación contable válida. Revisa el catálogo.')
    const signo = cuenta.tipo === 'Pasivo' || cuenta.tipo === 'Patrimonio' || cuenta.tipo === 'Ingreso' ? -1n : 1n
    grupos[cuenta.tipo].push({ cuenta, saldo: c.final * signo, movimiento: (c.debe - c.haber) * signo })
  }
  for (const filas of Object.values(grupos)) filas.sort((a, b) => a.cuenta.codigo.localeCompare(b.cuenta.codigo, 'es', { numeric: true }))
  const suma = (tipo: TipoCuenta, campo: 'saldo' | 'movimiento') => grupos[tipo].reduce((s, c) => s + c[campo], 0n)
  const resultadoPeriodo = suma('Ingreso', 'movimiento') - suma('Costo', 'movimiento') - suma('Gasto', 'movimiento')
  const resultadoAcumulado = suma('Ingreso', 'saldo') - suma('Costo', 'saldo') - suma('Gasto', 'saldo')
  const activo = suma('Activo', 'saldo'), pasivo = suma('Pasivo', 'saldo'), patrimonio = suma('Patrimonio', 'saldo')
  return { grupos, resultadoPeriodo, resultadoAcumulado, activo, pasivo, patrimonio, diferencia: activo - pasivo - patrimonio - resultadoAcumulado }
}
