import { useEffect, useMemo, useRef, useState } from 'react'
import { requestPublica } from '../../api/client'
import simboloKensei from '../../assets/kensei-symbol.png'
import './tiendaPublica.css'

type Institucion = { nombre: string; apiUrl: string | null }
type Producto = { id: string; codigo: string; nombre: string; imagenDataUrl: string; precioVentaGTQ: number | null; precioVentaUSD: number | null; unidad: string | null; categoria?: string | null; precioOriginalGTQ?: number | null; precioOriginalUSD?: number | null; porcentajeOferta?: number | null; nombreOferta?: string | null; ofertaHastaUtc?: string | null }
type SesionTienda = { token: string; cliente: { nombre: string; correo: string } }
type Respuesta = { empresa: string; items: Producto[] }
type Carrito = Record<string, number>

export default function TiendaPublicaPage({ codigo }: { codigo: string }) {
  const [api, setApi] = useState(''), [empresa, setEmpresa] = useState('Kensei'), [items, setItems] = useState<Producto[]>([])
  const [busqueda, setBusqueda] = useState(''), [moneda, setMoneda] = useState<'GTQ'|'USD'>('GTQ'), [carrito, setCarrito] = useState<Carrito>({}), [carritoAbierto, setCarritoAbierto] = useState(false)
  const [sesion, setSesion] = useState<SesionTienda|null>(null), [modoCuenta, setModoCuenta] = useState<'registro'|'ingreso'|null>(null)
  const [nombre, setNombre] = useState(''), [correo, setCorreo] = useState(''), [telefono, setTelefono] = useState(''), [password, setPassword] = useState(''), [direccion, setDireccion] = useState('')
  const [error, setError] = useState(''), [aviso, setAviso] = useState(''), [busy, setBusy] = useState(false), [confirmando, setConfirmando] = useState(false)
  const [productoAgregado, setProductoAgregado] = useState<Producto|null>(null)
  const avisoCarritoTimer = useRef<number|undefined>(undefined)
  useEffect(() => {
    let vivo = true
    void requestPublica<Institucion>('/api/auth/institucion/' + encodeURIComponent(codigo)).then(async empresaApi => {
      if (!empresaApi.apiUrl || new URL(empresaApi.apiUrl).protocol !== 'https:') throw new Error('La tienda todavía no tiene una API HTTPS configurada.')
      const url = empresaApi.apiUrl.replace(/\/$/, '')
      const r = await fetch(`${url}/api/tienda/${encodeURIComponent(codigo)}/catalogo`, { headers: { 'ngrok-skip-browser-warning': '1' } })
      if (!r.ok) throw new Error(r.status === 404 ? 'No encontramos esta tienda o todavía no tiene artículos publicados.' : 'No se pudo cargar la tienda. Intenta de nuevo más tarde.')
      const datos = await r.json() as Respuesta
      if (vivo) { setApi(url); setEmpresa(datos.empresa); setItems(datos.items) }
    }).catch(e => { if (vivo) setError(e instanceof Error ? e.message : 'No se pudo abrir la tienda.') })
    const guardada = sessionStorage.getItem(`kensei-store-${codigo}`)
    if (guardada) { try { setSesion(JSON.parse(guardada) as SesionTienda) } catch { sessionStorage.removeItem(`kensei-store-${codigo}`) } }
    return () => { vivo = false }
  }, [codigo])
  const catalogo = useRef<HTMLElement>(null)
  const [categoria, setCategoria] = useState('')
  const categorias = useMemo(() => [...new Set(items.flatMap(p => p.categoria ? [p.categoria] : []))].sort((a,b) => a.localeCompare(b,'es')), [items])
  const visibles = useMemo(() => items.filter(p => (!categoria || p.categoria === categoria) && (p.nombre + ' ' + p.codigo).toLocaleLowerCase().includes(busqueda.trim().toLocaleLowerCase())), [items, busqueda, categoria])
  useEffect(() => {
    catalogo.current?.scrollTo({ left: 0 })
  }, [categoria, busqueda, codigo])
  function moverCatalogo(direccion: number) {
    const fila = catalogo.current
    if (!fila) return
    const reducido = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    fila.scrollBy({ left: direccion * fila.clientWidth, behavior: reducido ? 'auto' : 'smooth' })
  }
  const cantidad = Object.values(carrito).reduce((a,b)=>a+b,0)
  const total = items.reduce((s,p)=>s+(carrito[p.id]??0)*Number(moneda==='GTQ'?p.precioVentaGTQ:p.precioVentaUSD??0),0)
  const precio = (p: Producto) => moneda === 'GTQ' ? p.precioVentaGTQ : p.precioVentaUSD
  const precioOriginal = (p: Producto) => moneda === 'GTQ' ? p.precioOriginalGTQ : p.precioOriginalUSD
  function agregarAlCarrito(producto: Producto) {
    setCarrito(actual => ({ ...actual, [producto.id]: (actual[producto.id] ?? 0) + 1 }))
    setProductoAgregado(producto)
    window.clearTimeout(avisoCarritoTimer.current)
    avisoCarritoTimer.current = window.setTimeout(() => setProductoAgregado(null), 3000)
  }
  useEffect(() => () => window.clearTimeout(avisoCarritoTimer.current), [])
  async function enviar<T>(path: string, body: unknown, bearer?: string): Promise<T> {
    const response = await fetch(`${api}/api/tienda/${encodeURIComponent(codigo)}/${path}`, { method:'POST', headers:{'Content-Type':'application/json', ...(bearer?{Authorization:`Bearer ${bearer}`}:{})}, body:JSON.stringify(body) })
    const data = await response.json().catch(()=>({message:'La operación no se completó.'})) as {message?:string}
    if (!response.ok) throw new Error(data.message ?? 'La operación no se completó.')
    return data as T
  }
  async function autenticar(event: React.FormEvent) {
    event.preventDefault(); setBusy(true); setError(''); setAviso('')
    try {
      const result = await enviar<SesionTienda>(modoCuenta==='registro'?'clientes':'sesion',{correo,password,...(modoCuenta==='registro'?{nombre,telefono}:{})})
      setSesion(result); sessionStorage.setItem(`kensei-store-${codigo}`,JSON.stringify(result)); setModoCuenta(null); setPassword(''); setAviso(`Qué gusto verte, ${result.cliente.nombre}.`)
    } catch(e) { setError(e instanceof Error?e.message:'No se pudo ingresar.') } finally { setBusy(false) }
  }
  async function cerrarSesion() {
    if (sesion && api) { try { await fetch(`${api}/api/tienda/${encodeURIComponent(codigo)}/sesion`, { method:'DELETE', headers:{Authorization:`Bearer ${sesion.token}`} }) } catch { /* Limpia la sesión local aunque no haya conexión. */ } }
    setSesion(null); sessionStorage.removeItem(`kensei-store-${codigo}`)
  }
  async function pedir() {
    if (!sesion) { setModoCuenta('registro'); setError('Crea tu cuenta o ingresa para continuar con el pedido.'); return }
    if (!direccion.trim()) { setError('Escribe la dirección de entrega para enviar el pedido.'); return }
    setBusy(true); setError(''); setAviso('')
    try {
      const r = await enviar<{numero:string;mensaje:string}>('pedidos',{moneda,direccionEntrega:direccion,lineas:items.filter(p=>carrito[p.id]>0).map(p=>({articuloId:p.id,cantidad:carrito[p.id]}))},sesion.token)
      setAviso(`Pedido ${r.numero} recibido. ${r.mensaje}`); setCarrito({}); setDireccion(''); setConfirmando(false)
    } catch(e) { setError(e instanceof Error?e.message:'No se pudo enviar el pedido.') } finally { setBusy(false) }
  }
  return <main className="tienda-shell">
    <header className="tienda-header"><a className="tienda-marca" href={`/tienda/${encodeURIComponent(codigo)}`} aria-label={`${empresa}, tienda Kensei`}><span className="tienda-logo">K</span><span><strong>{empresa}</strong><small>TIENDA EN LÍNEA · KENSEI</small></span></a><div className="tienda-cuenta">{sesion?<><span>Hola, {sesion.cliente.nombre}</span><button onClick={()=>void cerrarSesion()}>Cerrar sesión</button></>:<button onClick={()=>setModoCuenta('ingreso')}>Ingresar</button>}<button className="tienda-carrito-link" type="button" aria-label={`Abrir carrito, ${cantidad} artículos`} aria-expanded={carritoAbierto} onClick={()=>setCarritoAbierto(true)}>Mi carretilla <b>{cantidad}</b></button></div></header>
    <section className="tienda-hero"><p>COMPRA EN LÍNEA · {empresa.toLocaleUpperCase()}</p><h1>Encuentra lo que buscas</h1><span>Explora nuestro catálogo y envía tu pedido para confirmar disponibilidad y entrega.</span></section>
    <div className="tienda-toolbar"><label className="tienda-buscar"><span className="sr-only">Buscar artículos</span><input value={busqueda} onChange={e=>setBusqueda(e.target.value)} placeholder="Buscar productos…"/></label><label className="tienda-moneda">Moneda<select value={moneda} onChange={e=>setMoneda(e.target.value as 'GTQ'|'USD')}><option value="GTQ">GTQ · Quetzal</option><option value="USD">USD · Dólar</option></select></label></div>
    {error&&<p className="tienda-alerta" role="alert">{error}</p>}{aviso&&<p className="tienda-aviso" role="status">{aviso}</p>}
    <div className="tienda-catalogo-controles">
      <label>Categorías
        <select value={categoria} onChange={e => setCategoria(e.target.value)}>
          <option value="">Todas las categorías</option>
          {categorias.map(nombre => <option key={nombre}>{nombre}</option>)}
        </select>
      </label>
      {sesion && visibles.length > 1 && <div aria-label="Navegación del catálogo">
        <button type="button" aria-label="Productos anteriores" onClick={() => moverCatalogo(-1)}>←</button>
        <button type="button" aria-label="Productos siguientes" onClick={() => moverCatalogo(1)}>→</button>
      </div>}
    </div>
    {visibles.length?<section ref={catalogo} className={sesion ? 'tienda-productos tienda-productos-carrusel' : 'tienda-productos'} aria-label="Catálogo de productos">{visibles.map(p=><article className="tienda-producto" key={p.id}>{p.porcentajeOferta&&<span className="tienda-oferta-badge">-{Number(p.porcentajeOferta)}% · {p.nombreOferta||'Oferta'}</span>}<div className="tienda-foto">{p.imagenDataUrl?<img src={p.imagenDataUrl} alt={p.nombre}/>:<span aria-hidden="true">K</span>}</div><p className="tienda-codigo">{p.codigo}{p.unidad?` · ${p.unidad}`:''}</p><h2>{p.nombre}</h2>{precioOriginal(p)!=null&&<del className="tienda-precio-original">{moneda==='GTQ'?'Q':'$'}{Number(precioOriginal(p)).toFixed(2)}</del>}<strong className="tienda-precio">{moneda==='GTQ'?'Q':'$'}{Number(precio(p)??0).toFixed(2)}</strong><button disabled={!precio(p)||busy} onClick={()=>agregarAlCarrito(p)}>Agregar al carrito</button></article>)}</section>:!error?<p className="tienda-vacia">{items.length?'No hay coincidencias. Cambia la búsqueda.':'La tienda aún no tiene productos publicados.'}</p>:null}
    {productoAgregado&&<div className="tienda-asistente-aviso" role="status" aria-live="polite"><span className="tienda-asistente-emblema"><img src={simboloKensei} alt=""/></span><span><strong>¡Artículo agregado al carrito!</strong><small>{productoAgregado.nombre}</small></span><span className="tienda-asistente-destello" aria-hidden="true">✓</span></div>}
    {carritoAbierto&&<div className="tienda-carrito-fondo" role="presentation" onMouseDown={e=>{if(e.target===e.currentTarget)setCarritoAbierto(false)}}><aside className="tienda-carrito tienda-carrito-panel" id="mi-carrito" role="dialog" aria-modal="true" aria-labelledby="titulo-carrito"><header className="tienda-carrito-titulo"><div><p>RESUMEN DE COMPRA</p><h2 id="titulo-carrito">Mi carretilla <span>{cantidad} {cantidad===1?'artículo':'artículos'}</span></h2></div><button className="tienda-carrito-cerrar" type="button" aria-label="Cerrar carrito" onClick={()=>setCarritoAbierto(false)}>×</button></header>{error&&<p className="tienda-alerta tienda-carrito-error" role="alert">{error}</p>}{items.filter(p=>carrito[p.id]>0).map(p=><div className="tienda-linea" key={p.id}><div className="tienda-linea-producto">{p.imagenDataUrl?<img src={p.imagenDataUrl} alt=""/>:<span className="tienda-linea-foto">K</span>}<div><strong>{p.nombre}</strong><small>{moneda==='GTQ'?'Q':'$'}{Number(precio(p)??0).toFixed(2)} c/u</small></div></div><div className="tienda-cantidad"><button aria-label={`Quitar uno de ${p.nombre}`} onClick={()=>setCarrito(c=>({...c,[p.id]:Math.max(0,c[p.id]-1)}))}>−</button><span>{carrito[p.id]}</span><button aria-label={`Agregar uno de ${p.nombre}`} onClick={()=>agregarAlCarrito(p)}>+</button><button className="tienda-quitar" onClick={()=>setCarrito(c=>({...c,[p.id]:0}))}>Quitar</button></div><strong className="tienda-linea-subtotal">{moneda==='GTQ'?'Q':'$'}{((carrito[p.id]??0)*Number(precio(p)??0)).toFixed(2)}</strong></div>)}{cantidad===0?<div className="tienda-carrito-vacio"><span aria-hidden="true">🛒</span><h3>Tu carretilla está vacía</h3><p>Agrega productos del catálogo y aparecerán aquí.</p><button type="button" onClick={()=>setCarritoAbierto(false)}>Seguir comprando</button></div>:<div className="tienda-carrito-resumen"><div><span>Subtotal</span><strong>{moneda==='GTQ'?'Q':'$'}{total.toFixed(2)}</strong></div><small>El pedido se enviará para confirmar disponibilidad y entrega.</small>{!confirmando?<button className="tienda-comprar" disabled={busy} onClick={()=>{setError('');setConfirmando(true)}}>Continuar con el pedido</button>:<div className="tienda-checkout"><h3>Entrega y confirmación</h3><p>Tu solicitud quedará pendiente de revisión. No se cobrará ni se descontará inventario al enviarla.</p><label>Dirección de entrega<textarea value={direccion} onChange={e=>setDireccion(e.target.value)} maxLength={500}/></label>{!sesion&&<button onClick={()=>setModoCuenta('registro')}>Crear cuenta de cliente</button>}<button className="tienda-comprar" disabled={busy} onClick={()=>void pedir()}>{busy?'Enviando…':'Enviar pedido'}</button></div>}</div>}</aside></div>}
    <footer className="tienda-footer">Tienda conectada con <strong>Kensei ERP</strong> · Cuenta de cliente independiente de los usuarios y licencias de la empresa.</footer>
    {modoCuenta&&<div className="tienda-modal-fondo" role="presentation" onMouseDown={e=>{if(e.target===e.currentTarget)setModoCuenta(null)}}><section className="tienda-modal" role="dialog" aria-modal="true" aria-labelledby="tienda-cuenta-titulo"><button className="tienda-modal-cerrar" onClick={()=>setModoCuenta(null)} aria-label="Cerrar">×</button><p>CUENTA DE CLIENTE</p><h2 id="tienda-cuenta-titulo">{modoCuenta==='registro'?'Crea tu cuenta':'Bienvenido de nuevo'}</h2><form onSubmit={e=>void autenticar(e)}>{modoCuenta==='registro'&&<><label>Nombre completo<input required maxLength={160} value={nombre} onChange={e=>setNombre(e.target.value)}/></label><label>Teléfono<input maxLength={40} value={telefono} onChange={e=>setTelefono(e.target.value)}/></label></>}<label>Correo electrónico<input type="email" autoComplete="email" required maxLength={254} value={correo} onChange={e=>setCorreo(e.target.value)}/></label><label>Contraseña<input type="password" autoComplete={modoCuenta==='registro'?'new-password':'current-password'} required minLength={modoCuenta==='registro'?10:1} maxLength={128} value={password} onChange={e=>setPassword(e.target.value)}/></label><button className="tienda-comprar" disabled={busy}>{busy?'Procesando…':modoCuenta==='registro'?'Crear cuenta':'Ingresar'}</button></form><button className="tienda-cambiar-modo" onClick={()=>setModoCuenta(modoCuenta==='registro'?'ingreso':'registro')}>{modoCuenta==='registro'?'Ya tengo una cuenta':'Soy nuevo, crear una cuenta'}</button><small>Esta cuenta sirve para comprar en la tienda y no consume una licencia de usuario Kensei.</small></section></div>}
  </main>
}
