const campos = new Set(['netoDisponible', 'reduccionInventarioGtq', 'costoSalida', 'acreditado', 'importe', 'salidaGtq', 'deudaCanceladaGtq', 'diferenciaGtq', 'saldoPendiente', 'saldoPosterior', 'pagado', 'importeGtq', 'neto', 'iva', 'totalGtq', 'netoGtq', 'ivaGtq', 'costo', 'importePendienteGtq', 'costoApertura', 'valorTotal', 'costoPromedio', 'costoAplicado', 'valorMovimiento', 'valorFinal', 'costoDocumento', 'tipoCambio', 'costoAnterior', 'costoNuevo', 'valorEntradaAnterior', 'valorEntradaNuevo', 'diferencia', 'valorAnterior', 'valorNuevo', 'promedioAnterior', 'promedioNuevo', 'valorEsperado', 'valorInventario', 'valorContable', 'importeContable', 'variacionValor', 'valorBase', 'valorApertura'])
export function parseValoracion<T>(text: string): T {
  return JSON.parse(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
    (match, key: string | undefined, colon: string, value: string) => key && campos.has(JSON.parse(key)) ? `${key}${colon}"${value}"` : match)) as T
}
export function textoValor(value: number | string, digits = 4): string {
  if (typeof value === 'number') return value.toLocaleString('es-GT', { minimumFractionDigits: 0, maximumFractionDigits: digits })
  const m = /^(-?)(\d+)(?:\.(\d+))?$/.exec(value)
  if (!m) throw new Error('Importe recibido con formato inválido.')
  const fraction = m[3] ?? ''
  const scale = 10n ** BigInt(digits)
  let units = BigInt(m[2]) * scale + BigInt(fraction.slice(0, digits).padEnd(digits, '0') || '0')
  if (Number(fraction[digits] ?? 0) >= 5) units += 1n
  const decimals = (units % scale).toString().padStart(digits, '0').replace(/0+$/, '')
  return `${units === 0n ? '' : m[1]}${(units / scale).toLocaleString('es-GT')}${decimals ? '.' + decimals : ''}`
}
