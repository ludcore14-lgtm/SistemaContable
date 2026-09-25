import { request } from './client'
import { parseAsientos, totales } from '../features/asientos/importes'
import { serializar } from '../features/asientos/crear'
import type { AsientoForm } from '../features/asientos/crear'

export type DetalleAsiento = { id: string; cuentaContableId: string; linea: number; descripcion: string | null; debeOriginal: string; haberOriginal: string; debe: string; haber: string }
export type Asiento = {
  moneda: string; tipoCambio: string; fechaTipoCambio: string | null; fuenteTipoCambio: string;
  id: string; empresaId: string; periodoContableId: string; fecha: string; numero: number; concepto: string
  tipoDocumento: string | null; documentoReferencia: string | null; createdBy: string | null
  createdAtUtc: string; updatedAtUtc: string | null; anulado: boolean; fechaAnulacionUtc: string | null
  anuladoPor: string | null; motivoAnulacion: string | null; detalles: DetalleAsiento[]
}
const ruta = (empresaId: string) => `/api/empresas/${encodeURIComponent(empresaId)}/asientos-contables`
function parseOne(text: string) {
  const result = parseAsientos<Asiento>(text)
  totales(result.detalles)
  return result
}
export const asientosApi = {
  crear: (empresaId: string, form: AsientoForm) => request<Asiento>(ruta(empresaId), { method: 'POST', body: serializar(form) }, parseOne),
  listar: (empresaId: string, signal?: AbortSignal) => request<Asiento[]>(ruta(empresaId), { signal }, text => {
    const result = parseAsientos<Asiento[]>(text)
    result.forEach(row => totales(row.detalles))
    return result
  }),
  obtener: (empresaId: string, id: string, signal?: AbortSignal) => request<Asiento>(`${ruta(empresaId)}/${encodeURIComponent(id)}`, { signal }, parseOne),
}
