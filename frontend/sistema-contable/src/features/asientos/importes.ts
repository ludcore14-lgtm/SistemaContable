import { sinCerosDecimales } from '../../utils/numeros.ts'
// Conserva los decimales del JSON antes de que JavaScript los convierta a double.
// La alternativa de cadena completa evita interpretar texto dentro de conceptos.
export function parseAsientos<T>(text: string): T {
  return JSON.parse(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
    (match, key: string | undefined, colon: string, value: string) =>
      key && ['debe', 'haber', 'debeOriginal', 'haberOriginal', 'tipoCambio'].includes(JSON.parse(key)) ? `${key}${colon}"${value}"` : match)) as T
}

export function centavos(value: string): bigint {
  const match = /^(\d+)(?:\.(\d{1,2})0*)?$/.exec(value)
  if (!match) throw new Error('El servidor devolvió un importe con formato no válido.')
  return BigInt(match[1]) * 100n + BigInt((match[2] ?? '').padEnd(2, '0'))
}

export function importe(value: bigint): string {
  const absolute = value < 0n ? -value : value
  return sinCerosDecimales(`${value < 0n ? '-' : ''}${(absolute / 100n).toLocaleString('es-GT')}.${(absolute % 100n).toString().padStart(2, '0')}`)
}

export function totales(detalles: { debe: string; haber: string }[]) {
  return detalles.reduce((sum, row) => ({ debe: sum.debe + centavos(row.debe), haber: sum.haber + centavos(row.haber) }), { debe: 0n, haber: 0n })
}
