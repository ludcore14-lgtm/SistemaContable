export const tiposCuenta = ['Activo', 'Pasivo', 'Patrimonio', 'Ingreso', 'Costo', 'Gasto'] as const
export type TipoCuenta = typeof tiposCuenta[number]
export type Cuenta = {
  id: string
  empresaId: string
  cuentaPadreId: string | null
  codigo: string
  nombre: string
  tipo: TipoCuenta
  activa: boolean
}
export type CuentaForm = Omit<Cuenta, 'id' | 'empresaId'>
