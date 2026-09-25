import { mensajeApi } from './errores'
import { obtenerSesion, guardarSesion } from './sesion'

const baseUrl = (import.meta.env.VITE_API_URL ?? 'https://localhost:7280').replace(/\/$/, '')
export class ErrorApi extends Error {
  codigo?: string
  constructor(message: string, codigo?: string) { super(message); this.name = 'ErrorApi'; this.codigo = codigo }
}

export async function request<T>(path: string, options: RequestInit = {}, parseJson?: (text: string) => T): Promise<T> {
  let response: Response
  try {
    response = await fetch(`${baseUrl}${path}`, {
      ...options,
      headers: { ...(options.body ? { 'Content-Type': 'application/json' } : {}), ...(obtenerSesion() ? { Authorization: `Bearer ${obtenerSesion()!.token}` } : {}), ...options.headers },
    })
  } catch (error) {
    if (options.signal?.aborted) throw error
    throw new Error('No se pudo conectar con el servidor. Comprueba que el backend esté iniciado.', { cause: error })
  }
  if (!response.ok) {
    if (response.status === 401 && obtenerSesion()) guardarSesion(null)
    const raw = await response.text()
    let body: unknown = raw
    try { body = JSON.parse(raw) } catch { /* Algunas respuestas de la API son texto. */ }
    const codigo = body && typeof body === 'object' && 'codigo' in body && typeof body.codigo === 'string' ? body.codigo : undefined
    throw new ErrorApi(mensajeApi(body, response.status), codigo)
  }
  if (response.status === 204) return undefined as T
  return parseJson ? parseJson(await response.text()) : response.json() as Promise<T>
}
