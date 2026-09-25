export type Sesion = { usuarioId: string; nombre: string; nombreUsuario: string; esSuperUsuario: boolean; token: string; empresas: { id: string; nombre: string }[]; empresaId?: string; permisos: string[] }
let actual: Sesion | null = null
export const obtenerSesion = () => actual
export function guardarSesion(sesion: Sesion | null) { actual = sesion; window.dispatchEvent(new Event('sesion-cambio')) }
export function puede(codigo: string) { return !!actual && (actual.esSuperUsuario || actual.permisos.includes(codigo)) }
