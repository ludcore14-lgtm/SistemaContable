export function mensajeApi(body: unknown, status: number): string {
  const fallback = status === 401 ? 'La sesión no es válida o ha vencido. Inicia sesión nuevamente.'
    : status === 403 ? 'No tienes permiso para realizar esta acción en la empresa seleccionada.'
    : status === 409 ? 'No se pudo guardar por un conflicto. Revisa el número del asiento y el estado del período.'
    : status === 400 ? 'Revisa los datos ingresados. El servidor rechazó la solicitud.'
    : status >= 500 ? 'El servidor no pudo completar la operación. Intenta nuevamente más tarde.'
    : `No fue posible completar la operación (${status}).`
  if (typeof body === 'string' && body.trim() && !body.trim().startsWith('<')) return body
  if (!body || typeof body !== 'object') return fallback
  const data = body as Record<string, unknown>
  if (data.errors && typeof data.errors === 'object') {
    const mensajes = Object.values(data.errors).flat().filter((v): v is string => typeof v === 'string')
    if (mensajes.length) return mensajes.join(' ')
  }
  for (const key of ['detail', 'message']) {
    if (typeof data[key] === 'string' && data[key].trim()) return data[key]
  }
  return fallback
}
