export function leerClientes<T>(text: string): T {
 return JSON.parse(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
 (match, key: string | undefined, colon: string, value: string) => key && JSON.parse(key) === 'limiteCredito' ? `${key}${colon}"${value}"` : match)) as T
}
export function enviarCliente(form: { limiteCredito: string; [key: string]: unknown }): string {
 const limite = form.limiteCredito.trim()
 if (!/^\d{1,16}(?:\.\d{1,2})?$/.test(limite)) throw new Error('El límite debe ser positivo o cero, con hasta dos decimales y sin separadores de miles.')
 return JSON.stringify({ ...form, limiteCredito: '__limite_cliente__' }).replace('"limiteCredito":"__limite_cliente__"', `"limiteCredito":${limite.replace(/^0+(?=\d)/, '')}`)
}
