import type { CatalogoForm, CatalogoInventario, TipoCatalogo } from '../../api/inventario.ts'
import { tiposProducto } from './tiposProducto.ts'

export function validarCatalogo(form: CatalogoForm, tipo: TipoCatalogo, unidades: CatalogoInventario[], bodegas: CatalogoInventario[]): string | null {
  const codigo = form.codigo.trim()
  if ((!codigo && tipo!=='productos') || codigo.length > 30 || (codigo && !/^[a-zA-Z0-9][a-zA-Z0-9._-]*$/.test(codigo))) return 'Ingresa un código de hasta 30 caracteres: letras, números, punto, guion o guion bajo, sin espacios.'
  if (!form.nombre.trim() || form.nombre.trim().length > 200) return 'Ingresa un nombre de hasta 200 caracteres.'
  if (tipo === 'productos' && !unidades.some(u => u.id === form.unidadMedidaId && u.activo && u.tipo === 'unidades')) return 'Selecciona una unidad de medida activa de esta empresa.'
  if (tipo === 'productos' && form.tipoProducto!=='Servicio' && !bodegas.some(b => b.id === form.bodegaPredeterminadaId && b.activo && b.tipo === 'bodegas')) return 'Selecciona una bodega activa de esta empresa.'
  if (tipo === 'productos' && !form.tipoArticuloId && !tiposProducto.some(t => t.valor === form.tipoProducto)) return 'Selecciona el tipo de artículo.'
  if (tipo === 'productos' && [form.precioVentaGTQ, form.precioVentaUSD].some(p => p?.trim() && !/^\d{1,10}(\.\d{1,2})?$/.test(p.trim()))) return 'Los precios admiten hasta dos decimales, sin separadores de miles.'
  return null
}
