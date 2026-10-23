type Linea = { lineaOrden: number; articuloId: string; pendiente: string; existencia: string; activo: boolean; permiteDecimales: boolean }
export function cantidadExacta(s: string): bigint {
 if (!/^\d+(?:\.\d{1,4})?$/.test(s.trim())) throw new Error('Usa cantidades con hasta cuatro decimales, sin separadores de miles.')
 const [e, f = ''] = s.trim().split('.')
 const n = BigInt(e) * 10000n + BigInt(f.padEnd(4, '0'))
 if (n > 9999999990000n) throw new Error('La cantidad supera el límite permitido.')
 return n
}
export function textoCantidad(n: bigint): string { return `${n / 10000n}.${String(n % 10000n).padStart(4, '0')}` }
export function cantidadesIniciales(lineas: Linea[]) {
 const result: Record<number, string> = {}
 for (const l of lineas) result[l.lineaOrden] = textoCantidad(cantidadExacta(l.pendiente))
 return result
}
export function enviarEntrega(p: { ordenId: string; bodegaId: string; versionOrden: string; solicitudId: string; observaciones: string; lineas: (Linea & { entregar: string })[] }) {
 const usados = new Map<string, bigint>()
 const lineas = p.lineas.flatMap(l => {
  const n = cantidadExacta(l.entregar)
  if (n !== cantidadExacta(l.pendiente)) throw new Error('La cantidad de entrega debe ser la pendiente de la orden y no se puede modificar.')
  if (!n) return []
  if (!l.activo) throw new Error('El artículo no está disponible para venta.')
  if (!l.permiteDecimales && n % 10000n) throw new Error('La unidad requiere cantidades enteras.')
  if (n > cantidadExacta(l.pendiente)) throw new Error('La cantidad supera el pendiente de la orden.')
  const total = (usados.get(l.articuloId) ?? 0n) + n; usados.set(l.articuloId, total)
  if (total > cantidadExacta(l.existencia)) throw new Error('Existencia insuficiente en la bodega para las líneas seleccionadas.')
  return [`{"lineaOrden":${l.lineaOrden},"cantidad":${textoCantidad(n)}}`]
 })
 if (!lineas.length) throw new Error('Selecciona al menos una cantidad a entregar.')
 const { lineas: omitidas, ...datos } = p
 void omitidas
 return `${JSON.stringify(datos).slice(0, -1)},"lineas":[${lineas.join(',')}]}`
}
