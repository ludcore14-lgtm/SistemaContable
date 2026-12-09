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
  precioVentaGTQ?: string | null
  precioVentaUSD?: string | null
  tipoArticuloId?: string | null
  tipoProducto: string | null
  permiteDecimales: boolean | null
  createdAtUtc: string
  updatedAtUtc: string | null
  imagenDataUrl?: string | null
  tiendaVisible?: boolean
}

export type CatalogoForm = {
  codigo: string
  nombre: string
  unidadMedidaId: string
  bodegaPredeterminadaId: string
  precioVentaGTQ?: string
  precioVentaUSD?: string
  tipoArticuloId?: string
  tipoProducto: string
  permiteDecimales: boolean
  imagenDataUrl?: string
  tiendaVisible?: boolean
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
          precioVentaGTQ: tipo === "productos" ? form.precioVentaGTQ?.trim() || null : null,
          precioVentaUSD: tipo === "productos" ? form.precioVentaUSD?.trim() || null : null,
          codigo: form.codigo.trim(),
          nombre: form.nombre.trim(),

          unidadMedidaId:
            tipo === 'productos' ? form.unidadMedidaId : null,

          bodegaPredeterminadaId:
            tipo === 'productos' && form.tipoProducto!=='Servicio' ? form.bodegaPredeterminadaId || null : null,

          tipoArticuloId: tipo === 'productos' ? form.tipoArticuloId || null : null,
          tipoProducto:
            tipo === 'productos' ? form.tipoProducto : null,

          permiteDecimales:
            tipo === 'unidades' ? form.permiteDecimales : null,
          imagenDataUrl: tipo === 'productos' ? form.imagenDataUrl ?? '' : null,
          tiendaVisible: tipo === 'productos' ? Boolean(form.tiendaVisible) : false,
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
