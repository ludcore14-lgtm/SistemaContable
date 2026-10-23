export type ClienteBuscable = { codigo: string; nombre: string; identificacion?: string | null; primerNombre?: string | null; segundoNombre?: string | null; primerApellido?: string | null; segundoApellido?: string | null; tipoIdentificacion?: string | null; numeroIdentificacion?: string | null }
const normalizar = (s: string) => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().trim()
export function coincideCliente(c: ClienteBuscable, consulta: string): boolean {
 const texto = normalizar([c.codigo,c.nombre,c.identificacion,c.primerNombre,c.segundoNombre,c.primerApellido,c.segundoApellido,c.tipoIdentificacion,c.numeroIdentificacion].filter(Boolean).join(' '))
 const compacto = texto.replace(/[\s-]/g, '')
 return normalizar(consulta).split(/\s+/).filter(Boolean).every(t => texto.includes(t) || compacto.includes(t.replace(/-/g, '')))
}
