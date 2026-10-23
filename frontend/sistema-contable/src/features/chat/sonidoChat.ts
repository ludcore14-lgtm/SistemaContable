import { obtenerSesion } from '../../api/sesion'

let audio: AudioContext | undefined
let ultimoAviso = 0
const clave = () => `kensei.chat.sonido.${obtenerSesion()?.usuarioId ?? ''}`
export function sonidoHabilitado() {
 try { return localStorage.getItem(clave()) !== 'no' } catch { return true }
}
export async function prepararSonido() {
 if (!estaHabilitado()) return
 try { audio ??= new AudioContext(); await audio.resume() } catch { /* El contador visual permanece disponible. */ }
}
export function cambiarSonido(activado: boolean) {
 try { localStorage.setItem(clave(), activado ? 'si' : 'no') } catch { /* Mantener la opción durante esta sesión. */ }
 preferencias.set(clave(), activado)
 if (activado) void prepararSonido().then(() => reproducirAviso(true))
 window.dispatchEvent(new Event('chat-sonido'))
}
const preferencias = new Map<string, boolean>()
export function estaHabilitado() { return preferencias.get(clave()) ?? sonidoHabilitado() }
export function reproducirAviso(prueba = false) {
 if (!estaHabilitado() || !audio || audio.state !== 'running' || !prueba && Date.now() - ultimoAviso < 3000) return
 ultimoAviso = Date.now()
 const ahora = audio.currentTime
 for (const [demora, frecuencia] of [[0, 660], [0.15, 880]]) {
  const tono = audio.createOscillator(); const volumen = audio.createGain()
  tono.type = 'sine'; tono.frequency.value = frecuencia
  volumen.gain.setValueAtTime(0, ahora + demora)
  volumen.gain.linearRampToValueAtTime(0.16, ahora + demora + 0.015)
  volumen.gain.exponentialRampToValueAtTime(0.001, ahora + demora + 0.2)
  tono.connect(volumen); volumen.connect(audio.destination)
  tono.start(ahora + demora); tono.stop(ahora + demora + 0.22)
  tono.onended = () => { tono.disconnect(); volumen.disconnect() }
 }
}
