export type Ocupacion = { id: string; fecha: string; hora: string; fin: string; estado: string }
export const minutos = (hora: string) => { const [h, m] = hora.split(':').map(Number); return h * 60 + m }
export const horaMinutos = (valor: number) => `${String(Math.floor(valor / 60)).padStart(2, '0')}:${String(valor % 60).padStart(2, '0')}`
export function sumarDias(fecha: string, dias: number) { const d = new Date(fecha + 'T12:00:00Z'); d.setUTCDate(d.getUTCDate() + dias); return d.toISOString().slice(0, 10) }
export function inicioSemana(fecha: string) { const dia = new Date(fecha + 'T12:00:00Z').getUTCDay(); return sumarDias(fecha, -(dia === 0 ? 6 : dia - 1)) }
export function espacios(fecha: string, desde: string, hasta: string, duracion: number, ocupados: Ocupacion[]) {
 const inicio = minutos(desde), fin = minutos(hasta)
 if (!Number.isFinite(inicio) || !Number.isFinite(fin) || fin <= inicio || inicio < 0 || fin >= 1440 || duracion < 15 || duracion > 120) return []
 const resultado: { hora: string; fin: string; ocupado: boolean }[] = []
 for (let t = inicio; t + duracion <= fin; t += 15) resultado.push({ hora: horaMinutos(t), fin: horaMinutos(t + duracion), ocupado: ocupados.some(c => c.fecha === fecha && c.estado !== 'Cancelado' && minutos(c.hora) < t + duracion && minutos(c.fin) > t) })
 return resultado
}
