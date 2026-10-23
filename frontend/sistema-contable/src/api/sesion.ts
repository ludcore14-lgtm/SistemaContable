import { debeRenovar } from './renovacion'
export type Sesion = { usuarioId: string; nombre: string; nombreUsuario: string; esSuperUsuario: boolean; esPropietario?: boolean; token: string; empresas: { id: string; nombre: string }[]; empresaId?: string; permisos: string[] }
let modulosLicencia: string[] | null = null
export function actualizarModulosLicencia(modulos: string[] | null) { modulosLicencia = modulos; window.dispatchEvent(new Event('licencia-cambio')) }
let actual: Sesion | null = null
export const obtenerSesion = () => actual
export function guardarSesion(sesion: Sesion | null) { actual = sesion; modulosLicencia = null; window.dispatchEvent(new Event('sesion-cambio')) }
export function puede(codigo: string) {
  const prefijo = codigo.split('.')[0]
  const modulo = ({ inventario: 'inventarios', fel: 'ventas' } as Record<string, string>)[prefijo] ?? prefijo
  if (modulosLicencia && ['contabilidad','inventarios','compras','ventas','produccion','rh','consultas','educacion'].includes(modulo) && !modulosLicencia.includes(modulo)) return false
  return !!actual && (actual.esSuperUsuario || actual.permisos.includes(codigo))
}

let actividad = Date.now()
let renovando = false
for (const evento of ['pointerdown', 'keydown', 'input']) window.addEventListener(evento, () => { actividad = Date.now() }, { passive: true })
window.setInterval(() => { void renovar() }, 30000)
async function renovar() {
  const sesion = actual
  if (!sesion?.empresaId || renovando || document.visibilityState !== 'visible') return
  try {
    const expira = JSON.parse(atob(sesion.token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))).exp * 1000
    if (!debeRenovar(expira, actividad, Date.now())) return
    renovando = true
    const base = (import.meta.env.VITE_API_URL ?? 'https://localhost:7280').replace(/\/$/, '')
    const respuesta = await fetch(base + '/api/auth/seleccionar-empresa', { method: 'POST', headers: { 'ngrok-skip-browser-warning': '1', 'Content-Type': 'application/json', Authorization: `Bearer ${sesion.token}` }, body: JSON.stringify({ empresaId: sesion.empresaId }) })
    if (actual !== sesion) return
    if (respuesta.status === 401 || respuesta.status === 403) { guardarSesion(null); return }
    if (!respuesta.ok) return
    const datos = await respuesta.json() as { token: string; empresaId: string; permisos: string[] }
    if (actual !== sesion || datos.empresaId !== sesion.empresaId) return
    actual = { ...sesion, token: datos.token, permisos: datos.permisos }
    window.dispatchEvent(new Event('sesion-renovada'))
  } catch { /* Una interrupción de red permite reintentar mientras el token sea válido. */ }
  finally { renovando = false }
}
