import { request } from './client'
import { obtenerSesion } from './sesion'

export type Empresa = { id: string; nombre: string; codigoInstitucion?: string; nit: string | null; regimenIva: string; activa: boolean; createdAtUtc: string }
export type EmpresaForm = { nombre: string; codigoInstitucion?: string; nit: string; regimenIva: string }
export const empresasApi = {
  listar: async (signal?: AbortSignal) => { const all = await request<Empresa[]>('/api/empresas', { signal }); const s = obtenerSesion(); return s?.empresaId ? all.filter(x => x.id === s.empresaId) : [] },
  guardar: (form: EmpresaForm, id: string | null) => request<Empresa>(`/api/empresas${id ? `/${id}` : ''}`, { method: id ? 'PUT' : 'POST', body: JSON.stringify(form) }),
  desactivar: (id: string) => request<void>(`/api/empresas/${id}`, { method: 'DELETE' }),
}
