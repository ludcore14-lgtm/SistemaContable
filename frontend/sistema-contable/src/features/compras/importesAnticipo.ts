import { parseCompra } from './importesCompra.ts'

const campos = new Set(['pendiente', 'anticipoConsumidoGtq', 'saldoDisponible', 'saldoFactura', 'debe', 'haber'])
export function parseAnticipo<T>(text: string): T {
  return parseCompra<T>(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
    (match, key: string | undefined, colon: string, value: string) => key && campos.has(JSON.parse(key)) ? `${key}${colon}"${value}"` : match))
}
