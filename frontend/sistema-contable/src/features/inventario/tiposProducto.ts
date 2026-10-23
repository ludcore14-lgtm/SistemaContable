// Clasificación inicial, editable en el artículo y ampliable en etapas posteriores.
// No define cuentas contables ni reglas de valoración o depreciación.
export const tiposProducto = [
  { valor: 'Servicio', nombre: 'Servicio' },
  { valor: 'ActivoFijo', nombre: 'Activo fijo' },
  { valor: 'Venta', nombre: 'Para venta' },
  { valor: 'Produccion', nombre: 'Insumo para producción' },
] as const
export const nombreTipoProducto = (value: string | null | undefined) =>
  tiposProducto.find(t => t.valor === value)?.nombre ?? (value ? `Tipo no reconocido (${value})` : 'Pendiente de completar')
