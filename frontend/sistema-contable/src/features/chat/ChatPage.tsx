import { useEffect, useRef, useState } from 'react'
import { MessageSquare, RefreshCw, Send, Minus, X, Volume2, VolumeX } from 'lucide-react'
import { request } from '../../api/client'
import { obtenerSesion } from '../../api/sesion'
import { nuevoId } from '../../utils/identificadores'
import { cambiarSonido, estaHabilitado, prepararSonido, reproducirAviso } from './sonidoChat'
import './chat.css'
type Resumen = { internos: number; soporte: number; operador: boolean; pendientes: number; horario: string }
type Conversacion = { id: string; nombre: string; empresa?: string; ultimo: string | null; ultimoId: number; pendientes: number }
type Mensaje = { id: number; emisorId: string; texto: string; esSoporte: boolean; creadoUtc: string; nombre: string }
type Contenido = { conversacionId: string; mensajes: Mensaje[] }
type Soporte = { configurado: boolean; horario: string; conversacionId: string | null; contenido: Contenido | null }
type Canal = 'interno' | 'soporte' | 'atencion'
const errorTexto = (e: unknown) => e instanceof Error ? e.message : 'No se pudo completar la operación.'
const avisar = () => window.dispatchEvent(new Event('chat-cambio'))
export function BotonChat({ abrir }: { abrir: () => void }) {
 const empresa = obtenerSesion()?.empresaId; const [total, setTotal] = useState(0)
 useEffect(() => {
  if (!empresa) return
  const c = new AbortController(); let anterior: number | undefined; let cargando = false
  const cargar = async () => {
   if (cargando) return; cargando = true
   try {
    const r = await request<Resumen>(`/api/empresas/${empresa}/chat/resumen`, { signal: c.signal })
    if (c.signal.aborted) return
    const cantidad = r.internos + r.soporte + r.pendientes
    if (anterior !== undefined && cantidad > anterior) reproducirAviso()
    anterior = cantidad; setTotal(cantidad)
   } catch { /* Una desconexión no borra el contador recibido. */ } finally { cargando = false }
  }
  const preparar = () => prepararSonido()
  void cargar(); const t = setInterval(() => void cargar(), 5000)
  window.addEventListener('chat-cambio', cargar); document.addEventListener('visibilitychange', cargar)
  window.addEventListener('pointerdown', preparar, { passive: true }); window.addEventListener('keydown', preparar)
  return () => { c.abort(); clearInterval(t); window.removeEventListener('chat-cambio', cargar); document.removeEventListener('visibilitychange', cargar); window.removeEventListener('pointerdown', preparar); window.removeEventListener('keydown', preparar) }
 }, [empresa])
 return <button className="chat-acceso" title="Abrir mensajes y soporte" aria-label={`Mensajes y soporte${total ? `: ${total} sin leer` : ''}`} onClick={abrir}><MessageSquare size={21}/>{total > 0 && <span aria-hidden="true">{total > 99 ? '99+' : total}</span>}<span className="sr-only" role="status" aria-live="polite" aria-atomic="true">{total ? `${total} mensajes sin leer` : ''}</span></button>
}
export type EstadoChat = 'cerrado' | 'abierto' | 'minimizado'
export function VentanaChat({ estado, cambiar }: { estado: EstadoChat; cambiar: (estado: EstadoChat) => void }) {
 const [sonido, setSonido] = useState(estaHabilitado)
 useEffect(() => { const actualizar = () => setSonido(estaHabilitado()); window.addEventListener('chat-sonido', actualizar); return () => window.removeEventListener('chat-sonido', actualizar) }, [])
 if (estado === 'cerrado') return null
 return <section className={`chat-ventana ${estado === 'minimizado' ? 'minimizada' : ''}`} aria-label="Ventana de mensajes y soporte" onKeyDown={e => { if (e.key === 'Escape') { e.stopPropagation(); cambiar('cerrado') } }}>
  <header className="chat-ventana-barra"><button className="chat-ventana-titulo" aria-label={estado === 'minimizado' ? 'Restaurar ventana de chat' : 'Mensajes y soporte'} onClick={() => cambiar('abierto')}><MessageSquare size={19}/><strong>Mensajes y soporte</strong></button><div>
   <button aria-label={sonido ? 'Silenciar avisos del chat' : 'Activar y probar sonido del chat'} title={sonido ? 'Silenciar avisos' : 'Activar y probar sonido'} aria-pressed={sonido} onClick={() => cambiarSonido(!sonido)}>{sonido ? <Volume2 size={19}/> : <VolumeX size={19}/>}</button>
   {estado === 'abierto' && <button aria-label="Minimizar chat" title="Minimizar" onClick={() => cambiar('minimizado')}><Minus size={19}/></button>}
   <button aria-label="Cerrar chat" title="Cerrar" onClick={() => cambiar('cerrado')}><X size={19}/></button>
  </div></header>
  <div className="chat-ventana-cuerpo" hidden={estado === 'minimizado'}><ChatPage visible={estado === 'abierto'}/></div>
 </section>
}
export default function ChatPage({ visible = true }: { visible?: boolean }) {
 const sesion = obtenerSesion()!; const empresa = sesion.empresaId!; const raiz = `/api/empresas/${empresa}`
 const [canal, setCanal] = useState<Canal>(sesion.esPropietario ? 'atencion' : 'interno')
 const [resumen, setResumen] = useState<Resumen | null>(null); const [lista, setLista] = useState<Conversacion[]>([]); const [usuarios, setUsuarios] = useState<{ id: string; nombre: string; nombreUsuario: string }[]>([])
 const [seleccion, setSeleccion] = useState(''); const [destino, setDestino] = useState(''); const [mensajes, setMensajes] = useState<Mensaje[]>([]); const [texto, setTexto] = useState(''); const [, setConvSoporte] = useState<string | null>(null)
 const [ocupado, setOcupado] = useState(false); const [cargando, setCargando] = useState(false); const [error, setError] = useState(''); const [errorLista, setErrorLista] = useState(''); const [configurado, setConfigurado] = useState(true); const [revision, setRevision] = useState(0); const [hayAnteriores, setHayAnteriores] = useState(false)
 const solicitud = useRef<{ texto: string; id: string } | null>(null); const panel = useRef<HTMLDivElement>(null); const seguir = useRef(true)
 useEffect(() => { const c = new AbortController(); request<Resumen>(raiz + '/chat/resumen', { signal: c.signal }).then(setResumen).catch(() => {}); return () => c.abort() }, [raiz, revision])
 useEffect(() => { setSeleccion(''); setMensajes([]); setTexto(''); setError(''); seguir.current = true }, [canal])
 useEffect(() => { setMensajes([]); setTexto(''); setError(''); seguir.current = true }, [seleccion])
 useEffect(() => {
  if (canal === 'soporte') { setLista([]); return }
  const c = new AbortController(); const cargar = async () => { try { const resultado = await request<Conversacion[]>(canal === 'atencion' ? '/api/soporte' : raiz + '/chat', { signal: c.signal }); if (c.signal.aborted) return; setLista(resultado); setErrorLista(''); if (canal === 'interno') setUsuarios(await request(raiz + '/chat/usuarios', { signal: c.signal })) } catch (e) { if (!c.signal.aborted) setErrorLista(errorTexto(e)) } }
  void cargar(); const timer = setInterval(() => { if (document.visibilityState === 'visible') void cargar() }, 10000); return () => { c.abort(); clearInterval(timer) }
 }, [canal, raiz, revision])
 const urlMensajes = (id: string) => canal === 'atencion' ? `/api/soporte/${id}/mensajes` : `${raiz}/chat/${id}/mensajes`
 useEffect(() => {
  if (!visible || canal !== 'soporte' && !seleccion) return
  const c = new AbortController(); let ultimo = 0; let leido = 0; let inicializado = false; setCargando(true)
  async function cargar() {
   if (document.visibilityState === 'hidden') return
   try {
    let contenido: Contenido | null
    if (canal === 'soporte') { const s = await request<Soporte>(raiz + '/chat-soporte' + (ultimo ? `?despuesDe=${ultimo}` : ''), { signal: c.signal }); contenido = s.contenido; if (!c.signal.aborted) { setConvSoporte(s.conversacionId); setConfigurado(s.configurado) } }
    else { const url = canal === 'atencion' ? `/api/soporte/${seleccion}/mensajes` : `${raiz}/chat/${seleccion}/mensajes`; contenido = await request<Contenido>(url + (ultimo ? `?despuesDe=${ultimo}` : ''), { signal: c.signal }) }
    if (c.signal.aborted) return
    const nuevos = contenido?.mensajes ?? []
    if (inicializado && nuevos.some(m => m.emisorId !== sesion.usuarioId)) reproducirAviso()
    inicializado = true
    if (!ultimo) { setMensajes(nuevos); setHayAnteriores(nuevos.length === 50) } else if (nuevos.length) setMensajes(actual => [...new Map([...actual, ...nuevos].map(m => [m.id, m])).values()].sort((a,b) => a.id-b.id))
    if (nuevos.length && contenido) {
     ultimo = nuevos[nuevos.length - 1].id
     if (ultimo > leido) { const url = canal === 'soporte' ? `${raiz}/chat-soporte/${contenido.conversacionId}/leer` : canal === 'atencion' ? `/api/soporte/${seleccion}/leer` : `${raiz}/chat/${seleccion}/leer`; await request(url, { method: 'POST', body: JSON.stringify({ hastaId: ultimo }), signal: c.signal }); leido = ultimo; setLista(actual => actual.map(conversacion => conversacion.id === seleccion ? { ...conversacion, pendientes: 0 } : conversacion)); avisar() }
    }
    setError('')
   } catch (e) { if (!c.signal.aborted) setError(errorTexto(e)) } finally { if (!c.signal.aborted) setCargando(false) }
  }
  void cargar(); const t = setInterval(() => void cargar(), 5000); return () => { c.abort(); clearInterval(t) }
 }, [canal, seleccion, raiz, revision, visible, sesion.usuarioId])
 useEffect(() => { if (seguir.current && panel.current) panel.current.scrollTop = panel.current.scrollHeight }, [mensajes])
 const titulo = canal === 'soporte' ? 'Soporte de Kensei' : lista.find(c => c.id === seleccion)?.nombre ?? 'Selecciona una conversación'
 async function enviar() {
  if (ocupado || !texto.trim() || canal !== 'soporte' && !seleccion) return
  setOcupado(true); setError(''); const limpio = texto.trim()
  if (solicitud.current?.texto !== limpio) solicitud.current = { texto: limpio, id: nuevoId() }
  try { await request(canal === 'soporte' ? raiz + '/chat-soporte' : urlMensajes(seleccion), { method: 'POST', body: JSON.stringify({ texto: limpio, solicitudId: solicitud.current.id }) }); setTexto(''); solicitud.current = null; seguir.current = true; setRevision(v => v + 1); avisar() } catch (e) { setError(errorTexto(e)) } finally { setOcupado(false) }
 }
 async function anteriores() {
  if (!mensajes.length) return; setCargando(true)
  try { let contenido: Contenido | null; if (canal === 'soporte') contenido = (await request<Soporte>(raiz + `/chat-soporte?antesDe=${mensajes[0].id}`)).contenido; else contenido = await request<Contenido>(urlMensajes(seleccion) + `?antesDe=${mensajes[0].id}`); const antiguos = contenido?.mensajes ?? []; seguir.current = false; setMensajes(actual => [...new Map([...antiguos,...actual].map(m => [m.id,m])).values()].sort((a,b) => a.id-b.id)); setHayAnteriores(antiguos.length === 50) } catch (e) { setError(errorTexto(e)) } finally { setCargando(false) }
 }
 return <main className="app-shell chat-pagina"><header className="topbar"><div><p className="eyebrow">Comunicación de la empresa</p><h1>Mensajes y soporte</h1><p>{sesion.empresas.find(e => e.id === empresa)?.nombre}</p></div><button aria-label="Actualizar conversaciones" onClick={() => setRevision(v => v+1)}><RefreshCw size={18}/></button></header>
  <div className="chat-canales" role="tablist" aria-label="Tipo de conversación"><button role="tab" aria-selected={canal==='interno'} onClick={() => setCanal('interno')}>Chat interno</button>{!sesion.esPropietario && <button role="tab" aria-selected={canal==='soporte'} onClick={() => setCanal('soporte')}>Hablar con soporte</button>}{(resumen?.operador || sesion.esPropietario) && <button role="tab" aria-selected={canal==='atencion'} onClick={() => setCanal('atencion')}>Atención a empresas {resumen?.pendientes ? `(${resumen.pendientes})` : ''}</button>}</div>
  <div className={`chat-espacio ${canal==='soporte'?'solo-soporte':''}`}>
   {canal !== 'soporte' && <aside className="chat-conversaciones" aria-label="Conversaciones">{canal==='interno' && <form onSubmit={async e => { e.preventDefault(); if (!destino) return; setErrorLista(''); try { const c = await request<{id:string}>(raiz+'/chat',{method:'POST',body:JSON.stringify({usuarioId:destino})}); setSeleccion(c.id); setDestino(''); setRevision(v=>v+1) } catch (e) { setErrorLista(errorTexto(e)) } }}><label>Nueva conversación<select value={destino} onChange={e=>setDestino(e.target.value)}><option value="">Selecciona un compañero</option>{usuarios.map(u=><option key={u.id} value={u.id}>{u.nombre} · {u.nombreUsuario}</option>)}</select></label><button disabled={!destino}>Abrir conversación</button></form>}{errorLista && <p role="alert">{errorLista}</p>}{lista.map(c=><button className={seleccion===c.id?'activa':''} key={c.id} onClick={()=>setSeleccion(c.id)}><strong>{c.empresa ? c.empresa+' · ' : ''}{c.nombre}</strong><span>{c.ultimo?.slice(0,90) || 'Sin mensajes todavía'}</span>{c.pendientes>0 && <small>{c.pendientes} sin leer</small>}</button>)}{!lista.length && !errorLista && <p>No hay conversaciones todavía.</p>}</aside>}
   <section className="chat-hilo" aria-label={titulo}><header><h2>{titulo}</h2>{canal==='atencion' && <p>{lista.find(c=>c.id===seleccion)?.empresa}</p>}{canal==='soporte' && <><p>{resumen?.horario ?? 'Lunes a viernes, de 9:00 a 16:00. Emergencias de caída total fuera de horario según disponibilidad.'}</p>{!configurado && <p role="status">Tu mensaje quedará guardado. Falta habilitar la cuenta de soporte en esta instalación.</p>}</>}</header>
    <div className="chat-mensajes" role="log" aria-label="Historial de mensajes" ref={panel} onScroll={()=>{if(panel.current)seguir.current=panel.current.scrollHeight-panel.current.scrollTop-panel.current.clientHeight<120}}>{hayAnteriores && <button disabled={cargando} onClick={()=>void anteriores()}>Ver mensajes anteriores</button>}{mensajes.map(m=><article key={m.id} className={m.emisorId===sesion.usuarioId?'propio':''}><small>{m.esSoporte?'Soporte Kensei':m.nombre}</small><p>{m.texto}</p><time dateTime={m.creadoUtc}>{new Intl.DateTimeFormat('es-GT',{dateStyle:'short',timeStyle:'short',timeZone:'America/Guatemala'}).format(new Date(m.creadoUtc))}</time></article>)}{!mensajes.length && !cargando && (canal==='soporte'||seleccion) && <p className="chat-vacio">Escribe el primer mensaje de esta conversación.</p>}{cargando && <p role="status">Actualizando mensajes…</p>}</div>
    {error && <p role="alert" className="message error">{error}</p>}
    {(canal==='soporte'||seleccion) && <form className="chat-enviar" onSubmit={e=>{e.preventDefault();void enviar()}}><label className="sr-only" htmlFor="mensaje-chat">Mensaje</label><textarea id="mensaje-chat" maxLength={4000} placeholder="Escribe tu mensaje…" value={texto} disabled={ocupado} onChange={e=>setTexto(e.target.value)} onKeyDown={e=>{if(e.key==='Enter'&&!e.shiftKey){e.preventDefault();void enviar()}}}/><button className="primary-button" disabled={ocupado||!texto.trim()}><Send size={17}/>{ocupado?'Enviando…':'Enviar'}</button><small>{texto.length}/4000 · Mayús + Enter para otra línea</small></form>}
   </section>
  </div>
 </main>
}
