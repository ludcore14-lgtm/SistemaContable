import MarcaSistema from '../../components/MarcaSistema'
import fondoVideoUrl from '../../assets/nexora-login-1080p.mp4'
import './nexora-login.css'
import PasswordInput from './PasswordInput'
import SelectorTemaKensei from './SelectorTemaKensei'
import { useEffect, useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import { ErrorApi, request, requestPublica, seleccionarDestinoApi } from '../../api/client'
import { guardarSesion } from '../../api/sesion'
import type { Sesion } from '../../api/sesion'
import { codigoDesdeEnlace, codigoValido, guardarInstitucion, leerInstituciones, normalizarCodigo, olvidarInstitucion, ultimaInstitucion } from './memoriaInstituciones'
type Institucion = { id: string; codigo: string; codigoAcceso: string; nombre: string; apiUrl: string | null }

function transicionarPantalla(actualizar: () => void) {
  const documento = document as Document & { startViewTransition?: (actualizar: () => void) => unknown }
  if (documento.startViewTransition && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    documento.startViewTransition(() => flushSync(actualizar))
  } else actualizar()
}

export default function LoginPage() {
  const [usuario, setUsuario] = useState(''), [password, setPassword] = useState('')
  const [error, setError] = useState(''), [busy, setBusy] = useState(false)
  const [institucion, setInstitucion] = useState<Institucion | null>(null)
  const [codigo, setCodigo] = useState(''), [recordar, setRecordar] = useState(true)
  const [guardadas, setGuardadas] = useState(leerInstituciones)
  const [aviso, setAviso] = useState(''), [accesoHttps, setAccesoHttps] = useState(false)
  const [fondoVideo, setFondoVideo] = useState(true)
  const [bloqueo, setBloqueo] = useState(''), dialogo = useRef<HTMLDialogElement>(null)
  const resolucion = useRef(0)
  const usuarioInput = useRef<HTMLInputElement>(null)

  async function seleccionar(valor: string, memorizar: boolean) {
    const normalizado = normalizarCodigo(valor)
    const turno = ++resolucion.current
    setError(''); setAviso(''); setPassword(''); setUsuario(''); setAccesoHttps(false)
    setInstitucion(null); seleccionarDestinoApi(null)
    if (!codigoValido(normalizado)) { setError('Escribe un identificador de empresa válido.'); return }
    setBusy(true)
    try {
      const datos = await requestPublica<Institucion>('/api/auth/institucion/' + encodeURIComponent(normalizado))
      if (turno !== resolucion.current) return
      if (datos.codigo !== normalizado || !codigoValido(datos.codigoAcceso) || !datos.id || !datos.nombre) throw new Error('No se pudo comprobar la empresa. Contacta a soporte.')
      transicionarPantalla(() => { seleccionarDestinoApi(datos.apiUrl); setInstitucion(datos); setCodigo(datos.codigo) })
      if (memorizar) {
        if (!guardarInstitucion(datos)) setAviso('El navegador no permitió guardar la empresa. Puedes continuar sin recordarla.')
      } else olvidarInstitucion(datos.codigo)
      setGuardadas(leerInstituciones())
      setTimeout(() => usuarioInput.current?.focus(), 0)
    } catch (e) {
      if (turno !== resolucion.current) return
      seleccionarDestinoApi(null)
      if (e instanceof ErrorApi && e.codigo === 'acceso_https_vencido') setAccesoHttps(true)
      setError(e instanceof Error ? e.message : 'No se pudo comprobar la empresa.')
    } finally { if (turno === resolucion.current) setBusy(false) }
  }

  useEffect(() => {
    const contador = resolucion
    const elegido = codigoDesdeEnlace(window.location.search ?? '') || (leerInstituciones().length === 1 ? ultimaInstitucion() : '')
    if (elegido) void seleccionar(elegido, true)
    else seleccionarDestinoApi(null)
    return () => { contador.current++ }
    // Selection is resolved once on mount; all later changes are explicit user actions.
  }, [])
  useEffect(() => { if (bloqueo) dialogo.current?.showModal(); else dialogo.current?.close() }, [bloqueo])

  function cambiar() {
    resolucion.current++
    transicionarPantalla(() => {
      setBusy(false); guardarSesion(null); seleccionarDestinoApi(null)
      setInstitucion(null); setPassword(''); setUsuario(''); setCodigo(''); setError(''); setAviso('')
    })
    const url = new URL(window.location.href); url.searchParams.delete('institucion'); window.history.replaceState(null, '', url.pathname + url.search + url.hash)
  }

  return <main className="login-shell nexora-login">
    {fondoVideo && <video className="nexora-video-fondo" autoPlay muted loop playsInline preload="auto" aria-hidden="true" onError={() => setFondoVideo(false)}><source src={fondoVideoUrl} type="video/mp4" /></video>}
    <div className="kensei-tema-fondo" aria-hidden="true" />
    <form className="empresa-form" onSubmit={async e => {
      e.preventDefault()
      if (busy) return
      if (!institucion) { await seleccionar(codigo, recordar); return }
      setBusy(true); setError(''); setAccesoHttps(false)
      try {
        const result = await request<Sesion>('/api/auth/login', { method: 'POST', body: JSON.stringify({ nombreUsuario: usuario, password, empresaId: institucion.id, codigoInstitucion: institucion.codigoAcceso }) })
        if (result.empresaId !== institucion.id) throw new Error('La respuesta no corresponde a la empresa seleccionada.')
        setPassword(''); guardarSesion(result)
      } catch (e) {
        if (e instanceof ErrorApi && e.codigo === 'acceso_https_vencido') { setAccesoHttps(true); setPassword('') }
        else if (e instanceof ErrorApi && e.codigo === 'usuario_bloqueado') { setBloqueo(e.message); setPassword('') }
        else setError(e instanceof Error ? e.message : 'No se pudo iniciar sesión.')
      } finally { setBusy(false) }
    }}>
      <MarcaSistema /><h1 className="login-titulo-accesible">Iniciar sesión</h1>
      <div className="login-etapa" key={institucion ? `empresa-${institucion.codigo}` : 'seleccionar-empresa'}>
        {institucion ? <>
          <section className="login-institucion" aria-label="Empresa seleccionada"><small>Empresa seleccionada</small><strong>{institucion.nombre}</strong><span>{institucion.codigo}</span><button type="button" disabled={busy} onClick={cambiar}>Cambiar empresa</button></section>
          <a className="login-tienda" href={`/tienda/${encodeURIComponent(institucion.codigo)}`} target="_blank" rel="noreferrer">Ir a la tienda en línea <span aria-hidden="true">↗</span></a>
          <label>Nombre de usuario<input ref={usuarioInput} required placeholder="Nombre de usuario" autoComplete="username" disabled={busy} value={usuario} onChange={e => setUsuario(e.target.value)} /></label>
          <label>Contraseña<PasswordInput required autoComplete="current-password" disabled={busy} value={password} onChange={e => setPassword(e.target.value)} /></label>
        </> : <>
          <h2 className="login-subtitulo">Ingresa a tu empresa</h2>
          {!!guardadas.length && <section className="login-guardadas" aria-label="Empresas guardadas"><h3>Empresas guardadas en este navegador</h3>{guardadas.map(x => <div className="login-guardada" key={x.codigo}><button className="login-elegir" type="button" disabled={busy} onClick={() => void seleccionar(x.codigo, true)}><strong>{x.nombre}</strong><span>{x.codigo}</span></button><button className="login-olvidar" type="button" disabled={busy} aria-label={`Olvidar ${x.nombre}`} onClick={() => { olvidarInstitucion(x.codigo); setGuardadas(leerInstituciones()) }}>Olvidar</button></div>)}</section>}
          <label>Empresa<input required autoFocus autoComplete="off" autoCapitalize="characters" spellCheck={false} maxLength={64} placeholder="Código de empresa, ej. OPTICA-CENTRAL" disabled={busy} value={codigo} onChange={e => setCodigo(e.target.value)} /></label>
          <label className="login-recordar"><input type="checkbox" checked={recordar} disabled={busy} onChange={e => setRecordar(e.target.checked)} />Recordar empresa en este dispositivo</label>
        </>}
        {error && <p className="message error" role="alert">{error}</p>}
        {aviso && <p className="login-ayuda" role="status">{aviso}</p>}
        {accesoHttps && <button type="button" className="primary-button" onClick={() => { const url = new URL(window.location.href); url.searchParams.set('verificar-acceso', String(Date.now())); window.location.assign(url.href) }}>Volver a verificar acceso HTTPS</button>}
      </div>
      <button className="primary-button" disabled={busy}>{busy ? (institucion ? 'Ingresando…' : 'Comprobando empresa…') : institucion ? 'Iniciar sesión →' : 'Continuar →'}</button>
      <p className="login-ayuda">{institucion ? 'Usa la cuenta correspondiente a esta empresa.' : 'Solo se guardan empresas; nunca tu contraseña.'}</p>
      <SelectorTemaKensei compacto />
      <footer className="nexora-desarrollador"><strong>LM</strong> Desarrollado por LM Technologies</footer>
    </form>
    <dialog ref={dialogo} className="login-dialog" aria-labelledby="bloqueo-titulo" onCancel={() => setBloqueo('')} onClose={() => setBloqueo('')}><h2 id="bloqueo-titulo">Cuenta bloqueada</h2><p>{bloqueo}</p><button className="primary-button" autoFocus onClick={() => setBloqueo('')}>Entendido</button></dialog>
  </main>
}
