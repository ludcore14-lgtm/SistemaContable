import { request } from './client'
import type { Cuenta, CuentaForm } from '../features/cuentas/types'

const ruta = (empresaId: string) => `/api/empresas/${encodeURIComponent(empresaId)}/cuentas-contables`
export const cuentasApi = {
  listar: (empresaId: string, signal?: AbortSignal) => request<Cuenta[]>(ruta(empresaId), { signal }),
  guardar: (empresaId: string, form: CuentaForm, id: string | null) => {
    const { activa, ...creation } = form
    return request<Cuenta>(`${ruta(empresaId)}${id ? `/${encodeURIComponent(id)}` : ''}`, {
      method: id ? 'PUT' : 'POST', body: JSON.stringify(id ? { ...creation, activa } : creation),
    })
  },
  desactivar: (empresaId: string, id: string) => request<void>(`${ruta(empresaId)}/${encodeURIComponent(id)}`, { method: 'DELETE' }),
}
