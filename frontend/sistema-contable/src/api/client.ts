import { mensajeApi } from './errores'
import { obtenerSesion, guardarSesion } from './sesion'

const baseUrl = (import.meta.env.VITE_API_URL ?? 'https://localhost:7280').replace(/\/$/, '')
const directorioUrl = (import.meta.env.VITE_DIRECTORY_URL ?? baseUrl).replace(/\/$/, '')
let destinoSeleccionado: string | null = null
let solicitudesEnCurso = 0
export function baseApi() { return destinoSeleccionado ?? baseUrl }
export function seleccionarDestinoApi(destino: string | null) {
  if (destino !== null) {
    const url = new URL(destino)
    if (url.protocol !== 'https:' || url.username || url.password || url.search || url.hash) throw new Error('El servidor de la institución no tiene una dirección HTTPS válida.')
    destino = url.href.replace(/\/$/, '')
  }
  if (destino !== destinoSeleccionado && obtenerSesion()) guardarSesion(null)
  destinoSeleccionado = destino
}
export function requestPublica<T>(path: string, options: RequestInit = {}): Promise<T> { return request<T>(path, { ...options, cache: options.cache ?? 'default' }, undefined, true) }
export class ErrorApi extends Error {
  codigo?: string
  constructor(message: string, codigo?: string) { super(message); this.name = 'ErrorApi'; this.codigo = codigo }
}

export async function request<T>(path: string, options: RequestInit = {}, parseJson?: (text: string) => T, publica = false, indicadorCarga = true): Promise<T> {
  if (indicadorCarga) solicitudesEnCurso++
  if (indicadorCarga && typeof window !== 'undefined') window.dispatchEvent(new CustomEvent('kensei-request-count', { detail: solicitudesEnCurso }))
  try {
  let response: Response
  try {
    response = await fetch(`${publica ? directorioUrl : baseApi()}${path}`, {
      ...options,
      cache: publica ? (options.cache ?? 'default') : 'no-store',
      credentials: 'same-origin',
      redirect: 'manual',
      headers: { ...(!publica ? { 'ngrok-skip-browser-warning': '1' } : {}), ...(options.body ? { 'Content-Type': 'application/json' } : {}), ...(!publica && obtenerSesion() ? { Authorization: `Bearer ${obtenerSesion()!.token}` } : {}), ...options.headers },
    })
  } catch (error) {
    if (options.signal?.aborted) throw error
    throw new Error('No se pudo conectar con el servidor. Comprueba que el backend esté iniciado.', { cause: error })
  }
  if (response.type === 'opaqueredirect') throw new ErrorApi('La autorización del enlace HTTPS ha vencido. Verifica de nuevo el acceso por correo; tu contraseña de KENSEI no cambió.', 'acceso_https_vencido')
  if (!response.ok) {
    const raw = await response.text()
    if ((response.status === 401 || response.status === 403) && !response.headers.get('content-type')?.includes('json') && /^\s*(Unauthorized|Forbidden)\s*$/i.test(raw)) throw new ErrorApi('La protección HTTPS rechazó el acceso antes de llegar a KENSEI. Vuelve a verificar tu correo. Si se repite, el acceso temporal por PIN necesita otra configuración.', 'acceso_https_vencido')
    if (!publica && response.status === 401 && obtenerSesion()) guardarSesion(null)
    let body: unknown = raw
    try { body = JSON.parse(raw) } catch { /* Algunas respuestas de la API son texto. */ }
    const codigo = body && typeof body === 'object' && 'codigo' in body && typeof body.codigo === 'string' ? body.codigo : undefined
    throw new ErrorApi(mensajeApi(body, response.status), codigo)
  }
  if (response.status === 204) return undefined as T
  return parseJson ? parseJson(await response.text()) : response.json() as Promise<T>
  } finally {
    if (indicadorCarga) solicitudesEnCurso = Math.max(0, solicitudesEnCurso - 1)
    if (indicadorCarga && typeof window !== 'undefined') window.dispatchEvent(new CustomEvent('kensei-request-count', { detail: solicitudesEnCurso }))
  }
}

