import { centavos } from '../asientos/importes.ts'
import type { Asiento } from '../../api/asientos.ts'

export type FiltroLibro = { empresaId: string; desde: string; hasta: string }
export function validarFechas(desde: string, hasta: string): string | null {
  const fechaValida = (fecha: string) => /^\d{4}-\d{2}-\d{2}$/.test(fecha) &&
    !Number.isNaN(Date.parse(`${fecha}T00:00:00Z`)) && new Date(`${fecha}T00:00:00Z`).toISOString().slice(0, 10) === fecha
  if (!fechaValida(desde) || !fechaValida(hasta)) return 'Indica una fecha inicial y una fecha final válidas.'
  return desde > hasta ? 'La fecha inicial no puede ser posterior a la final.' : null
}
function ordenar(asientos: Asiento[]) {
  return [...asientos].sort((a, b) => a.fecha.localeCompare(b.fecha) || a.numero - b.numero || a.id.localeCompare(b.id))
}
export function diario(asientos: Asiento[], filtro: FiltroLibro) {
  const error = validarFechas(filtro.desde, filtro.hasta)
  if (error) throw new Error(error)
  const enRango = asientos.filter(a => a.empresaId === filtro.empresaId && a.fecha >= filtro.desde && a.fecha <= filtro.hasta)
  const vigentes = ordenar(enRango.filter(a => !a.anulado))
  const lineas = vigentes.flatMap(a => [...a.detalles].sort((x, y) => x.linea - y.linea || x.id.localeCompare(y.id)).map(d => ({
    id: `${a.id}-${d.id}`, asientoId: a.id, numero: a.numero, fecha: a.fecha, concepto: a.concepto,
    referencia: a.documentoReferencia, cuentaId: d.cuentaContableId, linea: d.linea,
    descripcion: d.descripcion, debe: centavos(d.debe), haber: centavos(d.haber),
  })))
  return { lineas, asientos: vigentes.length, anulados: enRango.filter(a => a.anulado).length,
    debe: lineas.reduce((s, l) => s + l.debe, 0n), haber: lineas.reduce((s, l) => s + l.haber, 0n) }
}
export function mayor(asientos: Asiento[], filtro: FiltroLibro, cuentaId: string) {
  const detalle = diario(asientos, filtro)
  // El saldo inicial usa TODO el historial anterior disponible, no solo el período seleccionado.
  const inicial = asientos.filter(a => a.empresaId === filtro.empresaId && !a.anulado && a.fecha < filtro.desde)
    .flatMap(a => a.detalles).filter(d => d.cuentaContableId === cuentaId)
    .reduce((s, d) => s + centavos(d.debe) - centavos(d.haber), 0n)
  let saldo = inicial
  const lineas = detalle.lineas.filter(l => l.cuentaId === cuentaId).map(l => {
    saldo += l.debe - l.haber
    return { ...l, saldo }
  })
  return { inicial, final: saldo, lineas,
    debe: lineas.reduce((s, l) => s + l.debe, 0n), haber: lineas.reduce((s, l) => s + l.haber, 0n) }
}
