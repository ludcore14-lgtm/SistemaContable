import { centavos } from './importes.ts'

export type LineaForm = { id: string; cuentaContableId: string; descripcion: string; debe: string; haber: string }
export type AsientoForm = { moneda?: string; tipoCambio?: string; fuenteTipoCambio?: string; fechaTipoCambio?: string; periodoContableId: string; fecha: string; numero: string; concepto: string; tipoDocumento: string; documentoReferencia: string; createdBy: string; detalles: LineaForm[] }
export type Periodo = { id: string; anio: number; mes: number; fechaInicio: string; fechaFin: string; cerrado: boolean }
type Cuenta = { id: string; cuentaPadreId: string | null; activa: boolean }
export function cuentasMovimiento<T extends Cuenta>(cuentas: T[]): T[] {
  const padres = new Set(cuentas.map(c => c.cuentaPadreId).filter(Boolean))
  return cuentas.filter(c => c.activa && !padres.has(c.id))
}
export function leerImporte(value: string): bigint {
  const normalized = value.trim().replace(',', '.') || '0'
  if (!/^\d+(?:\.\d{1,2})?$/.test(normalized)) throw new Error('Usa importes positivos con máximo dos decimales, sin separadores de miles.')
  const result = centavos(normalized)
  if (result > 999999999999999999n) throw new Error('El importe supera el máximo permitido (9999999999999999.99).')
  return result
}
export function balance(lineas: LineaForm[]) {
  return lineas.reduce((sum, row) => ({ debe: sum.debe + leerImporte(row.debe), haber: sum.haber + leerImporte(row.haber) }), { debe: 0n, haber: 0n })
}
export function validarLinea(row: LineaForm, disponibles: Cuenta[]): string | null {
  if (!disponibles.some(c => c.id === row.cuentaContableId)) return 'Selecciona una cuenta activa de movimiento.'
  if (row.descripcion.trim().length > 300) return 'La descripción admite 300 caracteres.'
  try {
    const debe = leerImporte(row.debe), haber = leerImporte(row.haber)
    if ((debe > 0n) === (haber > 0n)) return 'Ingresa un importe en Debe o Haber, solo en uno.'
  } catch (e) { return (e as Error).message }
  return null
}
export function validar(form: AsientoForm, periodos: Periodo[], cuentas: Cuenta[]): string | null {
  const periodo = periodos.find(p => p.id === form.periodoContableId && !p.cerrado)
  if (!periodo) return 'Selecciona un período abierto.'
  if (!form.fecha || form.fecha < periodo.fechaInicio || form.fecha > periodo.fechaFin) return 'La fecha debe estar dentro del período seleccionado.'
  if (!/^\d+$/.test(form.numero) || Number(form.numero) < 1 || Number(form.numero) > 2147483647) return 'El número debe ser un entero entre 1 y 2147483647.'
  if (!form.concepto.trim()) return 'Ingresa el concepto del asiento.'
  for (const [name, value, max] of [['Concepto', form.concepto, 500], ['Tipo de documento', form.tipoDocumento, 50], ['Referencia', form.documentoReferencia, 100], ['Usuario', form.createdBy, 100]] as const) {
    if (value.trim().length > max) return `${name}: máximo ${max} caracteres.`
  }
  if (form.detalles.length < 2) return 'Agrega al menos dos líneas.'
  const disponibles = cuentasMovimiento(cuentas)
  for (const [index, row] of form.detalles.entries()) {
    const error = validarLinea(row, disponibles)
    if (error) return `Línea ${index + 1}: ${error}`
  }
  const sum = balance(form.detalles)
  if (sum.debe !== sum.haber) return 'El asiento no está cuadrado. Revisa la diferencia entre Debe y Haber.'
  try { conversionGTQ(form) } catch(e) { return (e as Error).message }
  return null
}
function decimal(value: string) {
  const amount = leerImporte(value)
  return `${amount / 100n}.${(amount % 100n).toString().padStart(2, '0')}`
}
export function serializar(form: AsientoForm): string {
  const { detalles, numero, ...head } = form
  // Solo los importes validados se insertan como números JSON para conservar decimal(18,2).
  const lines = detalles.map(row => {
    const text = JSON.stringify({ cuentaContableId: row.cuentaContableId, descripcion: row.descripcion.trim() || null })
    return `${text.slice(0, -1)},"debe":${decimal(row.debe)},"haber":${decimal(row.haber)}}`
  })
  return `${JSON.stringify({ ...head, numero: Number(numero) }).slice(0, -1)},"detalles":[${lines.join(',')}]}`
}

export function conversionGTQ(form: AsientoForm) {
  const moneda = form.moneda ?? 'GTQ'
  const tasaTexto = form.tipoCambio ?? '1'
  if (!['GTQ', 'USD'].includes(moneda) || !/^\d+(?:\.\d{1,6})?$/.test(tasaTexto)) throw new Error('Indica moneda y tipo de cambio válidos, con hasta seis decimales.')
  const [entero, fraccion = ''] = tasaTexto.split('.')
  const tasa = BigInt(entero) * 1000000n + BigInt(fraccion.padEnd(6, '0'))
  if (tasa <= 0n || tasa > 9999999999n || moneda === 'GTQ' && tasa !== 1000000n) throw new Error('La tasa debe ser positiva. Para GTQ debe ser 1.')
  if (moneda === 'USD' && (!(form.fuenteTipoCambio ?? '').trim() || (form.fuenteTipoCambio ?? '').trim().length > 100 || form.fechaTipoCambio !== form.fecha)) throw new Error('Indica fuente y fecha de la tasa correspondiente al asiento.')
  const convertir = (valor: string) => (leerImporte(valor) * tasa + 500000n) / 1000000n
  const lineas = form.detalles.map(d => ({ debe: convertir(d.debe), haber: convertir(d.haber) }))
  if (lineas.some(d => d.debe > 999999999999999999n || d.haber > 999999999999999999n)) throw new Error('La conversión a GTQ supera el máximo permitido.')
  if (lineas.some(d => d.debe === 0n && d.haber === 0n)) throw new Error('Una línea se convierte en cero quetzales. Revisa los importes.')
  const total = lineas.reduce((a,d) => ({ debe: a.debe + d.debe, haber: a.haber + d.haber }), { debe: 0n, haber: 0n })
  if (total.debe !== total.haber) throw new Error('La conversión por línea deja una diferencia de redondeo en GTQ. Agrupa líneas de la misma cuenta o registra la diferencia explícitamente en un asiento GTQ documentado.')
  return total
}
