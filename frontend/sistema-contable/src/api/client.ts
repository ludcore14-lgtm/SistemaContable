const baseUrl = (import.meta.env.VITE_API_URL ?? 'http://localhost:5036').replace(/\/$/, '')

export async function request<T>(path: string, options: RequestInit = {}, parseJson?: (text: string) => T): Promise<T> {
  let response: Response
  try {
    response = await fetch(`${baseUrl}${path}`, {
      ...options,
      headers: { ...(options.body ? { 'Content-Type': 'application/json' } : {}), ...options.headers },
    })
  } catch (error) {
    if (options.signal?.aborted) throw error
    throw new Error('No se pudo conectar con el servidor. Comprueba que el backend esté iniciado.', { cause: error })
  }
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    const message = body?.errors ? Object.values(body.errors).flat().join(' ') : body?.detail ?? body?.title
    throw new Error(message || `No fue posible completar la operación (${response.status}).`)
  }
  if (response.status === 204) return undefined as T
  return parseJson ? parseJson(await response.text()) : response.json() as Promise<T>
}
