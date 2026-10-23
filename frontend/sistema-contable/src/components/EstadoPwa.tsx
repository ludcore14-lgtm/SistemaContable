import { createPortal } from 'react-dom'
import { useEffect, useState } from 'react'
type SolicitudInstalar = Event & { prompt: () => Promise<void>; userChoice: Promise<{outcome: string}> }
export default function EstadoPwa() {
 const [destino, setDestino] = useState<HTMLElement | null>(null)
 useEffect(() => {
  const encontrar = () => setDestino(document.getElementById('instalar-kensei-menu'))
  encontrar(); const observer = new MutationObserver(encontrar)
  observer.observe(document.body, {childList: true, subtree: true})
  return () => observer.disconnect()
 }, [])
 const [online, setOnline] = useState(navigator.onLine)
 const [instalar, setInstalar] = useState<SolicitudInstalar | null>(null)
 const [actualizacion, setActualizacion] = useState<ServiceWorkerRegistration | null>(null)
 const [ayuda, setAyuda] = useState(false)
 const [instalada, setInstalada] = useState(() => window.matchMedia('(display-mode: standalone)').matches)
 useEffect(() => {
  const conectado = () => setOnline(navigator.onLine)
  const ofrecer = (event: Event) => { event.preventDefault(); setInstalar(event as SolicitudInstalar) }
  const completado = () => { setInstalada(true); setInstalar(null) }
  window.addEventListener('online', conectado); window.addEventListener('offline', conectado)
  window.addEventListener('beforeinstallprompt', ofrecer); window.addEventListener('appinstalled', completado)
  let vigente = true
  if (import.meta.env.PROD && window.isSecureContext && 'serviceWorker' in navigator) {
   void navigator.serviceWorker.register('/sw.js', {updateViaCache: 'none'}).then(reg => {
    if (!vigente) return
    if (reg.waiting) setActualizacion(reg)
    reg.addEventListener('updatefound', () => { const worker = reg.installing; worker?.addEventListener('statechange', () => { if (vigente && worker.state === 'installed' && navigator.serviceWorker.controller) setActualizacion(reg) }) })
   }).catch(() => { /* El sistema sigue disponible aunque no se pueda instalar. */ })
  }
  return () => { vigente = false; window.removeEventListener('online', conectado); window.removeEventListener('offline', conectado); window.removeEventListener('beforeinstallprompt', ofrecer); window.removeEventListener('appinstalled', completado) }
 }, [])
 useEffect(() => { document.body.classList.toggle('nexora-sin-red', !online); return () => document.body.classList.remove('nexora-sin-red') }, [online])
 async function solicitar() { if (instalar) { await instalar.prompt(); await instalar.userChoice; setInstalar(null) } else setAyuda(value => !value) }
 function actualizar() {
  if (!window.confirm('Guarda tus cambios antes de actualizar. La aplicación se recargará y tendrás que iniciar sesión nuevamente. ¿Continuar?')) return
  navigator.serviceWorker.addEventListener('controllerchange', () => window.location.reload(), {once:true})
  actualizacion?.waiting?.postMessage('ACTUALIZAR')
 }
 return <aside className="estado-pwa" aria-label="Instalación y conexión">
 {!online && <p role="alert">Sin conexión. Vuelve a conectarte para consultar o guardar. Tus cambios en pantalla se conservarán mientras no cierres ni recargues la aplicación.</p>}
 {!instalada && destino && createPortal(<button type="button" onClick={() => void solicitar()}>Instalar KENSEI</button>, destino)}
 {actualizacion && <button onClick={actualizar}>Actualización disponible</button>}
 {ayuda && <div className="pwa-ayuda"><strong>Instalar en tu teléfono</strong><p>{!window.isSecureContext ? 'Abre KENSEI mediante una dirección HTTPS para poder instalarlo. La dirección HTTP de la red permite probar la vista móvil.' : 'Android: menú del navegador → Instalar aplicación o Añadir a pantalla de inicio. iPhone: abre en Safari → Compartir → Añadir a pantalla de inicio.'}</p><button onClick={() => setAyuda(false)}>Cerrar instrucciones</button></div>}
 </aside>
}
