import { request } from './client'

export type TipoCatalogo = 'productos' | 'unidades' | 'bodegas'

export type CatalogoInventario = {
  id: string
  empresaId: string
  tipo: TipoCatalogo
  codigo: string
  nombre: string
  activo: boolean
  unidadMedidaId: string | null
  bodegaPredeterminadaId: string | null
  tipoProducto: string | null
  permiteDecimales: boolean | null
  createdAtUtc: string
  updatedAtUtc: string | null
}

export type CatalogoForm = {
  codigo: string
  nombre: string
  unidadMedidaId: string
  bodegaPredeterminadaId: string
  tipoProducto: string
  permiteDecimales: boolean
}

const ruta = (empresa: string, tipo: TipoCatalogo) =>
  `/api/empresas/${encodeURIComponent(empresa)}/inventario/${tipo}`

export const inventarioApi = {
  listar: (empresa: string, tipo: TipoCatalogo, signal?: AbortSignal) =>
    request<CatalogoInventario[]>(ruta(empresa, tipo), { signal }),

  guardar: (
    empresa: string,
    tipo: TipoCatalogo,
    id: string | null,
    form: CatalogoForm,
  ) =>
    request<CatalogoInventario>(
      `${ruta(empresa, tipo)}${id ? `/${id}` : ''}`,
      {
        method: id ? 'PUT' : 'POST',
        body: JSON.stringify({
          codigo: form.codigo.trim(),
          nombre: form.nombre.trim(),

          unidadMedidaId:
            tipo === 'productos' ? form.unidadMedidaId : null,

          bodegaPredeterminadaId:
            tipo === 'productos' ? form.bodegaPredeterminadaId : null,

          tipoProducto:
            tipo === 'productos' ? form.tipoProducto : null,

          permiteDecimales:
            tipo === 'unidades' ? form.permiteDecimales : null,
        }),
      },
    ),

  estado: (
    empresa: string,
    row: CatalogoInventario,
    activo: boolean,
  ) =>
    request<CatalogoInventario>(
      `${ruta(empresa, row.tipo)}/${row.id}/${activo ? 'activar' : 'desactivar'}`,
      { method: 'PATCH' },
    ),
}