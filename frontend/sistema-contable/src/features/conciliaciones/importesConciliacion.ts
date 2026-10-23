import { parseCompra } from '../compras/importesCompra'
const campos = new Set(['saldoInicial', 'saldoFinal', 'saldoInicialLibro', 'saldoLibro', 'saldoBanco', 'saldoAjustado', 'diferencia', 'diferenciaExtracto', 'importe', 'debe', 'haber'])
export function parseConciliacion<T>(text: string): T {
  return parseCompra<T>(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
    (match, key: string | undefined, colon: string, value: string) => key && campos.has(JSON.parse(key)) ? `${key}${colon}"${value}"` : match))
}
