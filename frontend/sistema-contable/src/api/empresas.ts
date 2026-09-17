import { request } from './client'

export type Empresa = { id: string; nombre: string; nit: string | null; activa: boolean; createdAtUtc: string }
export type EmpresaForm = { nombre: string; nit: string }
export const empresasApi = {
  listar: (signal?: AbortSignal) => request<Empresa[]>('/api/empresas', { signal }),
  guardar: (form: EmpresaForm, id: string | null) => request<Empresa>(`/api/empresas${id ? `/${id}` : ''}`, { method: id ? 'PUT' : 'POST', body: JSON.stringify(form) }),
  desactivar: (id: string) => request<void>(`/api/empresas/${id}`, { method: 'DELETE' }),
}
