import PasswordInput from './PasswordInput'
import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion } from '../../api/sesion'
type Usuario = { id: string; nombres: string; apellidos: string; correo: string | null; nombreUsuario: string; activo: boolean; esSuperUsuario: boolean; area: string | null; bloqueado: boolean; intentosFallidos: number; bloqueadoHastaUtc: string | null }
type Rol = { id: string; nombre: string; descripcion: string | null }
type Permiso = { id: string; nombre: string; modulo: string; codigo: string; descripcion: string }
const mensaje = (e: unknown) => e instanceof Error ? e.message : 'No se pudo completar la operación.'
const enviar = (method: string, body: unknown) => ({ method, body: JSON.stringify(body) })

export default function AdministracionPage({ vista = 'usuarios' }: { vista?: 'usuarios' | 'roles' }) {
  const tab = vista
  const sesion = obtenerSesion(); const empresa = sesion?.empresaId ?? ''
  return <main className="app-shell"><header className="topbar"><div><p className="eyebrow">SuperUsuario</p><h1>{tab === 'usuarios' ? 'Usuarios' : 'Roles y permisos'}</h1><p>Usuarios locales, empresas, roles y permisos.</p></div></header>
    <p className="company-select">Empresa para asignaciones: <strong>{sesion?.empresas.find(x => x.id === empresa)?.nombre ?? 'Sin empresa seleccionada'}</strong></p>
    {tab === 'usuarios' ? <Usuarios key={empresa} empresa={empresa} /> : empresa ? <Roles key={empresa} empresa={empresa} /> : <p>Selecciona una empresa para administrar sus roles.</p>}
  </main>
}
function Usuarios({ empresa }: { empresa: string }) {
  const [usuarios, setUsuarios] = useState<Usuario[]>([]); const [selected, setSelected] = useState<Usuario | null>(null)
  const [version, setVersion] = useState(0); const [error, setError] = useState('')
  const [query, setQuery] = useState(''); const [soloBloqueados, setSoloBloqueados] = useState(false); const [unlocking, setUnlocking] = useState('')
  useEffect(() => { const c = new AbortController(); request<Usuario[]>('/api/admin/usuarios', { signal: c.signal }).then(setUsuarios).catch(e => { if (!c.signal.aborted) setError(mensaje(e)) }); return () => c.abort() }, [version])
  return <div className="security-grid"><section className="empresa-list"><div className="list-heading"><h2>Usuarios registrados</h2><button onClick={() => setSelected(null)}>Crear usuario</button></div>
    {error && <p role="alert">{error}</p>}<div className="user-filters"><label>Buscar usuario<input type="search" placeholder="Usuario, nombre o área" value={query} onChange={e => setQuery(e.target.value)} /></label><label className="checkbox"><input type="checkbox" checked={soloBloqueados} onChange={e => setSoloBloqueados(e.target.checked)} />Solo bloqueados</label></div><div className="table-wrap"><table><thead><tr><th>Usuario</th><th>Nombre / área</th><th>Estado</th><th>Acción</th></tr></thead><tbody>{usuarios.filter(u => (!soloBloqueados || u.bloqueado) && `${u.nombreUsuario} ${u.nombres} ${u.apellidos} ${u.area ?? ""}`.toLocaleLowerCase().includes(query.toLocaleLowerCase())).map(u => <tr key={u.id}><td><strong>{u.nombreUsuario}</strong>{u.esSuperUsuario && <small>SuperUsuario</small>}</td><td>{u.nombres} {u.apellidos}<small className="user-area">{u.area || 'Sin área asignada'}</small></td><td><span className={u.bloqueado ? 'locked-status' : ''}>{u.bloqueado ? 'Bloqueado' : u.activo ? 'Activo' : 'Inactivo'}</span>{u.bloqueado && <small className="user-area">{u.intentosFallidos} intentos fallidos</small>}</td><td><div className="user-actions"><button disabled={u.esSuperUsuario} onClick={() => setSelected(u)}>Administrar</button>{u.bloqueado && <button disabled={!!unlocking} onClick={async () => { setUnlocking(u.id); setError(''); try { await request(`/api/admin/usuarios/${u.id}/desbloquear`, { method: 'POST' }); setVersion(v => v + 1) } catch (e) { setError(mensaje(e)) } finally { setUnlocking('') } }}>{unlocking === u.id ? 'Desbloqueando…' : 'Desbloquear'}</button>}</div></td></tr>)}</tbody></table></div></section>
    <div><UsuarioForm key={selected?.id ?? 'nuevo'} usuario={selected} saved={u => { setSelected(u); setVersion(v => v + 1) }} />
    {selected && empresa && <Accesos key={`${selected.id}-${empresa}`} usuario={selected.id} empresa={empresa} />}</div>
  </div>
}
function UsuarioForm({ usuario, saved }: { usuario: Usuario | null; saved: (u: Usuario) => void }) {
  const [nombres, setNombres] = useState(usuario?.nombres ?? ''); const [apellidos, setApellidos] = useState(usuario?.apellidos ?? '')
  const [area, setArea] = useState(usuario?.area ?? '');
  const [correo, setCorreo] = useState(usuario?.correo ?? ''); const [password, setPassword] = useState(''); const [confirm, setConfirm] = useState('')
  const [activo, setActivo] = useState(usuario?.activo ?? true); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [success, setSuccess] = useState('')
  return <form className="empresa-form security-form" onSubmit={async e => { e.preventDefault(); setError(''); setSuccess('')
    if (!usuario && (password !== confirm || [...password].length < 10 || !/\p{Lu}/u.test(password) || !/[\p{P}\p{S}]/u.test(password))) { setError('Las contraseñas deben coincidir y contener 10 caracteres, una mayúscula y un carácter especial.'); return }
    setBusy(true); try { const u = await request<Usuario>(`/api/admin/usuarios${usuario ? '/' + usuario.id : ''}`, enviar(usuario ? 'PUT' : 'POST', { nombres, apellidos, area: area.trim() || null, correo: correo.trim() || null, password: usuario ? undefined : password, activo })); setPassword(''); setConfirm(''); setSuccess(`Guardado. Nombre de usuario: ${u.nombreUsuario}`); saved(u) } catch (e) { setError(mensaje(e)) } finally { setBusy(false) }
  }}><h2>{usuario ? `Usuario: ${usuario.nombreUsuario}` : 'Crear usuario local'}</h2>
    <label>Nombres<input required maxLength={200} value={nombres} onChange={e => setNombres(e.target.value)} autoComplete="given-name" /></label>
    <label>Apellidos<input required maxLength={200} value={apellidos} onChange={e => setApellidos(e.target.value)} autoComplete="family-name" /></label>
    <label>Área<input maxLength={100} placeholder="Ej. Contabilidad, Ventas, Administración" value={area} onChange={e => setArea(e.target.value)} /></label>
    <label>Correo (opcional)<input type="email" maxLength={200} value={correo} onChange={e => setCorreo(e.target.value)} autoComplete="email" /></label>
    {!usuario ? <><p className="form-help">El nombre de usuario se genera con 4 letras a partir de los nombres y apellidos. Si ya existe, se añade un número.</p><label>Contraseña inicial<PasswordInput required minLength={10} maxLength={256} autoComplete="new-password" value={password} onChange={e => setPassword(e.target.value)} /></label><label>Confirmar contraseña<PasswordInput required autoComplete="new-password" value={confirm} onChange={e => setConfirm(e.target.value)} /></label><small>Mínimo 10 caracteres, una mayúscula y un carácter especial. Comparte los datos de acceso directamente con el usuario.</small></> : <label className="checkbox"><input type="checkbox" checked={activo} onChange={e => setActivo(e.target.checked)} />Usuario activo</label>}
    {error && <p role="alert" className="message error">{error}</p>}{success && <p role="status" className="message success">{success}</p>}<button className="primary-button" disabled={busy}>{busy ? 'Guardando…' : 'Guardar usuario'}</button>
  </form>
}
function Accesos({ usuario, empresa }: { usuario: string; empresa: string }) {
  const [roles, setRoles] = useState<Rol[]>([]); const [ids, setIds] = useState<string[]>([]); const [activo, setActivo] = useState(false)
  const [ready, setReady] = useState(false); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [success, setSuccess] = useState('')
  const url = `/api/admin/usuarios/${usuario}/empresas/${empresa}`
  useEffect(() => { const c = new AbortController(); Promise.all([request<Rol[]>(`/api/admin/empresas/${empresa}/roles`, { signal: c.signal }), request<{ activo: boolean; rolIds: string[] }>(url, { signal: c.signal })]).then(([r, a]) => { setRoles(r); setIds(a.rolIds); setActivo(a.activo); setReady(true) }).catch(e => { if (!c.signal.aborted) setError(mensaje(e)) }); return () => c.abort() }, [empresa, url])
  return <form className="empresa-form security-form" onSubmit={async e => { e.preventDefault(); setBusy(true); setError(''); setSuccess(''); try { await request(url, enviar('PUT', { activo, rolIds: ids })); setSuccess('Acceso y roles guardados.') } catch (e) { setError(mensaje(e)) } finally { setBusy(false) } }}><h2>Acceso a la empresa seleccionada</h2><fieldset disabled={!ready || busy}><label className="checkbox"><input type="checkbox" checked={activo} onChange={e => setActivo(e.target.checked)} />Permitir acceso a esta empresa</label><p>Roles asignados</p>{roles.map(r => <label className="checkbox" key={r.id}><input type="checkbox" checked={ids.includes(r.id)} onChange={e => setIds(e.target.checked ? [...ids, r.id] : ids.filter(x => x !== r.id))} />{r.nombre}</label>)}{roles.length === 0 && <p>Crea primero un rol en «Roles y permisos».</p>}<button className="primary-button">Guardar acceso</button></fieldset>{error && <p role="alert" className="message error">{error}</p>}{success && <p role="status">{success}</p>}</form>
}
function Roles({ empresa }: { empresa: string }) {
  const [roles, setRoles] = useState<Rol[]>([]); const [selected, setSelected] = useState<Rol | null>(null); const [version, setVersion] = useState(0); const [error, setError] = useState('')
  useEffect(() => { const c = new AbortController(); request<Rol[]>(`/api/admin/empresas/${empresa}/roles`, { signal: c.signal }).then(setRoles).catch(e => { if (!c.signal.aborted) setError(mensaje(e)) }); return () => c.abort() }, [empresa, version])
  return <div className="security-grid"><section className="empresa-list"><div className="list-heading"><h2>Roles de la empresa</h2><button onClick={() => setSelected(null)}>Crear rol</button></div>{error && <p role="alert">{error}</p>}<ul className="role-list">{roles.map(r => <li key={r.id}><button aria-pressed={selected?.id === r.id} onClick={() => setSelected(r)}>{r.nombre}</button><p>{r.descripcion}</p></li>)}</ul></section><RolForm key={selected?.id ?? 'nuevo'} rol={selected} empresa={empresa} saved={r => { setSelected(r); setVersion(v => v + 1) }} /></div>
}
function RolForm({ rol, empresa, saved }: { rol: Rol | null; empresa: string; saved: (r: Rol) => void }) {
  const [nombre, setNombre] = useState(rol?.nombre ?? ''); const [descripcion, setDescripcion] = useState(rol?.descripcion ?? '')
  const [permisos, setPermisos] = useState<Permiso[]>([]); const [ids, setIds] = useState<string[]>([]); const [ready, setReady] = useState(false)
  const [error, setError] = useState(''); const [success, setSuccess] = useState(''); const [busy, setBusy] = useState(false)
  const base = `/api/admin/empresas/${empresa}/roles`
  useEffect(() => { const c = new AbortController(); Promise.all([request<Permiso[]>('/api/admin/permisos', { signal: c.signal }), rol ? request<string[]>(`${base}/${rol.id}/permisos`, { signal: c.signal }) : Promise.resolve([])]).then(([p, assigned]) => { setPermisos(p); setIds(assigned); setReady(true) }).catch(e => { if (!c.signal.aborted) setError(mensaje(e)) }); return () => c.abort() }, [base, rol])
  return <div className="empresa-form security-form"><form onSubmit={async e => { e.preventDefault(); setBusy(true); setError(''); setSuccess(''); try { const r = await request<Rol>(base + (rol ? '/' + rol.id : ''), enviar(rol ? 'PUT' : 'POST', { nombre, descripcion })); setSuccess('Rol guardado. Ahora puedes asignar sus permisos.'); saved(r) } catch (e) { setError(mensaje(e)) } finally { setBusy(false) } }}><h2>{rol ? 'Editar rol' : 'Crear rol'}</h2><label>Nombre<input required maxLength={100} value={nombre} onChange={e => setNombre(e.target.value)} /></label><label>Descripción<input maxLength={300} value={descripcion} onChange={e => setDescripcion(e.target.value)} /></label><button className="primary-button" disabled={busy}>Guardar rol</button></form>
    {rol && <form onSubmit={async e => { e.preventDefault(); setBusy(true); setError(''); setSuccess(''); try { await request(`${base}/${rol.id}/permisos`, enviar('PUT', { permisoIds: ids })); setSuccess('Permisos guardados. Los cambios se aplican inmediatamente en la API.') } catch (e) { setError(mensaje(e)) } finally { setBusy(false) } }}><h2>Permisos del rol</h2><p className="form-help">La administración de seguridad permanece reservada al SuperUsuario.</p><fieldset disabled={!ready || busy}>{permisos.filter(p => !p.codigo.startsWith('seguridad.')).map(p => <label className="checkbox" key={p.id} title={p.descripcion}><input type="checkbox" checked={ids.includes(p.id)} onChange={e => setIds(e.target.checked ? [...ids, p.id] : ids.filter(x => x !== p.id))} />{p.modulo} · {p.nombre}</label>)}<button className="primary-button">Guardar permisos</button></fieldset></form>}
    {error && <p role="alert" className="message error">{error}</p>}{success && <p role="status" className="message success">{success}</p>}
  </div>
}
