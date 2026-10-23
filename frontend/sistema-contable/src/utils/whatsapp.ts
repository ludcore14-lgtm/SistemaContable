/** Prepara un chat de WhatsApp para que la persona revise y envíe el mensaje manualmente. */
export function enlaceWhatsApp(numero: string | null | undefined, mensaje: string): string | null {
  const digitos = (numero ?? '').replace(/\D/g, '')
  const internacional = digitos.length === 8 ? `502${digitos}` : digitos
  if (internacional.length < 10 || internacional.length > 15) return null
  return `https://wa.me/${internacional}?text=${encodeURIComponent(mensaje)}`
}

export function abrirWhatsApp(numero: string | null | undefined, mensaje: string): boolean {
  const url = enlaceWhatsApp(numero, mensaje)
  if (!url) return false
  window.open(url, '_blank', 'noopener,noreferrer')
  return true
}
