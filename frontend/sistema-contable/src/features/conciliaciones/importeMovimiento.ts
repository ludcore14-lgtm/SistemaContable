import { textoValor } from '../inventario/importesValoracion'

export function textoImporteMovimiento(importe: string): string {
  return importe.trim() === '' ? 'Importe pendiente' : `Q${textoValor(importe, 2)}`
}
