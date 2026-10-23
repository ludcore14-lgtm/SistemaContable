import MarcaSistema from '../../components/MarcaSistema'
import './nexora-login.css'
import PasswordInput from './PasswordInput'
import { useEffect, useRef, useState } from 'react'
import { ErrorApi, request } from '../../api/client'
import { guardarSesion } from '../../api/sesion'
import type { Sesion } from '../../api/sesion'

export default function LoginPage() {
  const [usuario, setUsuario] = useState(''); const [password, setPassword] = useState('')
  const [error, setError] = useState(''); const [busy, setBusy] = useState(false)
  const [empresas, setEmpresas] = useState<{ id: string; nombre: string }[]>([]); const [empresaId, setEmpresaId] = useState('')
  const [cargando, setCargando] = useState(true); const [intento, setIntento] = useState(0); const [errorEmpresas, setErrorEmpresas] = useState('')
  const [accesoHttps, setAccesoHttps] = useState(false)
  const [fondoVideo, setFondoVideo] = useState(() => !window.matchMedia('(prefers-reduced-motion: reduce)').matches)
  useEffect(() => {
    const movimiento = window.matchMedia('(prefers-reduced-motion: reduce)')
    const cambiar = () => setFondoVideo(!movimiento.matches)
    movimiento.addEventListener('change', cambiar)
    return () => movimiento.removeEventListener('change', cambiar)
  }, [])
  const [bloqueo, setBloqueo] = useState(''); const dialogo = useRef<HTMLDialogElement>(null)
  useEffect(() => { const c = new AbortController(); request<{ id: string; nombre: string }[]>('/api/auth/empresas', { signal: c.signal }).then(setEmpresas).catch(e => { if (!c.signal.aborted) setErrorEmpresas(e instanceof Error ? e.message : 'No se pudieron cargar las empresas.') }).finally(() => { if (!c.signal.aborted) setCargando(false) }); return () => c.abort() }, [intento])
  useEffect(() => { if (bloqueo) dialogo.current?.showModal(); else dialogo.current?.close() }, [bloqueo])
  return <main className={`login-shell nexora-login ${fondoVideo ? 'con-video' : ''}`}>
    {fondoVideo && <video className="nexora-video-fondo" autoPlay muted loop playsInline preload="metadata" aria-hidden="true" onError={() => setFondoVideo(false)}><source src="/media/nexora-login.mp4" type="video/mp4"/></video>}
    <form className="empresa-form" onSubmit={async e => {
    e.preventDefault(); if (!empresaId) return; setBusy(true); setError(''); setAccesoHttps(false)
    try { const result = await request<Sesion>('/api/auth/login', { method: 'POST', body: JSON.stringify({ nombreUsuario: usuario, password, empresaId }) }); setPassword(''); guardarSesion(result) }
    catch (e) { if (e instanceof ErrorApi && e.codigo === 'acceso_https_vencido') { setAccesoHttps(true); setError(e.message); setPassword('') } else if (e instanceof ErrorApi && e.codigo === 'usuario_bloqueado') { setBloqueo(e.message); setPassword('') } else setError(e instanceof Error ? e.message : 'No se pudo iniciar sesión.') }
    finally { setBusy(false) }
  }}>
    <MarcaSistema/><h1 className="login-titulo-accesible">Iniciar sesión</h1>
    
    <label>Empresa<select required disabled={cargando || busy} value={empresaId} onChange={e => { setEmpresaId(e.target.value); setError('') }}><option value="">{cargando ? 'Cargando empresas…' : 'Selecciona una empresa'}</option>{empresas.map(x => <option key={x.id} value={x.id}>{x.nombre}</option>)}</select></label>
    {errorEmpresas && <p className="message error" role="alert">{errorEmpresas} <button type="button" onClick={() => { setErrorEmpresas(''); setCargando(true); setIntento(v => v + 1) }}>Reintentar</button></p>}
    {!cargando && !errorEmpresas && empresas.length === 0 && <p role="status">No hay empresas activas disponibles.</p>}
    <label>Nombre de usuario<input required placeholder="Nombre de usuario" autoComplete="username" autoFocus value={usuario} onChange={e => setUsuario(e.target.value)} /></label>
    <label>Contraseña<PasswordInput required autoComplete="current-password" value={password} onChange={e => setPassword(e.target.value)} /></label>
    {error && <p className="message error" role="alert">{error}</p>}
    {accesoHttps && <button type="button" className="primary-button" onClick={() => window.location.assign(`/?verificar-acceso=${Date.now()}`)}>Volver a verificar acceso HTTPS</button>}
    <button className="primary-button" disabled={busy || cargando || !empresaId}>{busy ? 'Ingresando…' : 'Iniciar sesión →'}</button>
  <footer className="nexora-desarrollador"><strong>LM</strong> Desarrollado por LM Technologies</footer></form><dialog ref={dialogo} className="login-dialog" aria-labelledby="bloqueo-titulo" onCancel={() => setBloqueo('')} onClose={() => setBloqueo('')}><h2 id="bloqueo-titulo">Cuenta bloqueada</h2><p>{bloqueo}</p><button className="primary-button" autoFocus onClick={() => setBloqueo('')}>Entendido</button></dialog></main>
}
