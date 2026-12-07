export type InstitucionGuardada = { codigo: string; nombre: string }
const CLAVE = 'kensei.instituciones.v1'
const ULTIMA = 'kensei.institucion.ultima.v1'
export function normalizarCodigo(valor: string): string {
  return valor.trim().normalize('NFD').replace(/[\u0300-\u036f]/g, '').toUpperCase().replace(/[^A-Z0-9]+/g, '-').replace(/^-|-$/g, '')
}
export function codigoValido(codigo: string): boolean { return /^[A-Z0-9](?:[A-Z0-9-]{0,62}[A-Z0-9])$/.test(codigo) && normalizarCodigo(codigo) === codigo }
export function leerInstituciones(storage: Storage = localStorage): InstitucionGuardada[] {
  try {
    const datos: unknown = JSON.parse(storage.getItem(CLAVE) ?? '[]')
    if (!Array.isArray(datos)) return []
    const vistos = new Set<string>()
    return datos.filter((x): x is InstitucionGuardada => !!x && typeof x === 'object' && typeof x.codigo === 'string' && codigoValido(x.codigo) && typeof x.nombre === 'string' && x.nombre.length > 0 && x.nombre.length <= 200 && !vistos.has(x.codigo) && !!vistos.add(x.codigo)).slice(0, 20).map(x => ({ codigo: x.codigo, nombre: x.nombre }))
  } catch { return [] }
}
export function guardarInstitucion(institucion: InstitucionGuardada, storage: Storage = localStorage): boolean {
  if (!codigoValido(institucion.codigo)) return false
  try {
    storage.setItem(CLAVE, JSON.stringify([{ codigo: institucion.codigo, nombre: institucion.nombre.slice(0, 200) }, ...leerInstituciones(storage).filter(x => x.codigo !== institucion.codigo)].slice(0, 20)))
    storage.setItem(ULTIMA, institucion.codigo)
    return true
  } catch { return false }
}
export function olvidarInstitucion(codigo: string, storage: Storage = localStorage): void {
  try { storage.setItem(CLAVE, JSON.stringify(leerInstituciones(storage).filter(x => x.codigo !== codigo))); if (storage.getItem(ULTIMA) === codigo) storage.removeItem(ULTIMA) } catch { /* Sigue disponible el acceso manual. */ }
}
export function ultimaInstitucion(storage: Storage = localStorage): string {
  try { const codigo = storage.getItem(ULTIMA) ?? ''; return leerInstituciones(storage).some(x => x.codigo === codigo) ? codigo : '' } catch { return '' }
}
export function codigoDesdeEnlace(search: string): string {
  const valor = new URLSearchParams(search).get('institucion') ?? ''
  if (valor.length > 200) return ''
  const codigo = normalizarCodigo(valor)
  return codigoValido(codigo) ? codigo : ''
}
