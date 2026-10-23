const campos = ['saldo', 'pagado', 'importe', 'tipoCambio', 'totalGtq', 'precioVentaGTQ', 'precioVentaUSD', 'entregada', 'pendiente', 'existencia', 'cantidad', 'precio', 'descuento', 'importe', 'total', 'base', 'impuesto', 'limiteCredito']
export function leerVentas<T>(text: string): T {
 return JSON.parse(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
 (match, key: string | undefined, colon: string, value: string) => key && campos.includes(JSON.parse(key)) ? `${key}${colon}"${value}"` : match)) as T
}
export type LineaForm = { articuloId: string; cantidad: string; precio: string; descuento: string; iva: number; motivoSinIva: string }
function decimal(s: string, decimales: number, max: bigint): bigint {
 const v = s.trim()
 if (!new RegExp(`^\\d+(?:\\.\\d{1,${decimales}})?$`).test(v)) throw new Error(`Usa números positivos o cero con hasta ${decimales} decimales, sin separadores de miles.`)
 const [entero, fraccion = ''] = v.split('.')
 const n = BigInt(entero) * 10n ** BigInt(decimales) + BigInt(fraccion.padEnd(decimales, '0'))
 if (n > max) throw new Error('El importe o cantidad supera el límite permitido.')
 return n
}
const redondear = (n: bigint, d: bigint) => (n + d / 2n) / d
export const dinero = (n: bigint) => `${n / 100n}.${String(n % 100n).padStart(2, '0')}`
export function calcularLinea(l: LineaForm) {
 const q = decimal(l.cantidad, 4, 9999999990000n), p = decimal(l.precio, 2, 999999999999n), descuento = decimal(l.descuento, 2, 10000n)
 if (q === 0n) throw new Error('La cantidad debe ser mayor que cero.')
 if (![0, 12].includes(l.iva)) throw new Error('Selecciona IVA 12% o sin IVA.')
 if (l.iva === 0 && !l.motivoSinIva.trim()) throw new Error('Indica el motivo para una línea sin IVA.')
 const total = redondear(q * p * (10000n - descuento), 100000000n)
 const base = redondear(total * 100n, BigInt(100 + l.iva))
 if (total > 999999999999999999n) throw new Error('El total supera el límite permitido.')
 return { total, base, impuesto: total - base }
}
export function calcularVenta(lineas: LineaForm[]) {
 if (!lineas.length || lineas.length > 100) throw new Error('Agrega entre 1 y 100 líneas.')
 const resultado = lineas.map(calcularLinea).reduce((a, l) => ({ total: a.total + l.total, base: a.base + l.base, impuesto: a.impuesto + l.impuesto }), { total: 0n, base: 0n, impuesto: 0n })
 if (resultado.total > 999999999999999999n) throw new Error('El total supera el límite permitido.')
 return resultado
}
export function enviarVenta(p: { lineas: LineaForm[]; [key: string]: unknown }): string {
 calcularVenta(p.lineas)
 const valor = JSON.stringify(p)
 return valor.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)("(?:\\.|[^"\\])*")|"(?:\\.|[^"\\])*"/g,
 (match, key: string | undefined, colon: string, value: string) => {
  if (!key || !['cantidad', 'precio', 'descuento'].includes(JSON.parse(key))) return match
  return `${key}${colon}${(JSON.parse(value) as string).trim().replace(/^0+(?=\d)/, '')}`
 })
}
