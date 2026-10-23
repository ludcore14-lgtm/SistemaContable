import type { ClienteBuscable } from './buscarCliente'
export type CriteriosCliente = { codigo: string; nombre: string; primerNombre: string; segundoNombre: string; primerApellido: string; segundoApellido: string; nit: string; tipoIdentificacion: string; numeroIdentificacion: string }
export const criteriosVacios: CriteriosCliente = { codigo: '', nombre: '', primerNombre: '', segundoNombre: '', primerApellido: '', segundoApellido: '', nit: '', tipoIdentificacion: '', numeroIdentificacion: '' }
const normalizar = (s: string | null | undefined) => (s ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().trim().replace(/\s+/g, ' ')
const contiene = (valor: string | null | undefined, consulta: string) => normalizar(valor).includes(normalizar(consulta))
const identificador = (s: string | null | undefined) => normalizar(s).replace(/[\s-]/g, '')
export function consultarClientes<T extends ClienteBuscable>(clientes: T[], criterios: CriteriosCliente): T[] {
 return clientes.filter(c => {
  const anterior = !c.primerNombre && !c.segundoNombre && !c.primerApellido && !c.segundoApellido
  return contiene(c.codigo, criterios.codigo) || identificador(c.codigo).includes(identificador(criterios.codigo))
   ? contiene(c.nombre, criterios.nombre)
    && (['primerNombre', 'segundoNombre', 'primerApellido', 'segundoApellido'] as const).every(k => !criterios[k].trim() || contiene(anterior ? c.nombre : c[k], criterios[k]))
    && identificador(c.identificacion).includes(identificador(criterios.nit))
    && (!criterios.tipoIdentificacion || c.tipoIdentificacion === criterios.tipoIdentificacion)
    && identificador(c.numeroIdentificacion).includes(identificador(criterios.numeroIdentificacion))
   : false
 })
}
