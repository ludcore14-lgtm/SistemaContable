import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, actualizarModulosLicencia } from '../../api/sesion'

type Contrato = { empresaId: string; revision: number; modalidad: string; desde: string; hasta: string; usuariosActivos: number; modulos: string[] }
type Estado = { estado: string; contrato: Contrato | null; usuariosActivos: number; disponibles: number | null; aviso: string | null; emisorConfigurado: boolean; diasRestantes: number | null; modulosAcceso?: string[] }
const nombres: Record<string, string> = { contabilidad: 'Contabilidad', inventarios: 'Inventarios', compras: 'Compras', ventas: 'Ventas y FEL', produccion: 'Producción', rh: 'Recursos humanos completo', consultas: 'Consultas', educacion: 'Educación' }
const estados: Record<string, string> = { activacion_pendiente: 'Activa la licencia de esta empresa', invalida: 'Licencia no válida · requiere renovación', sin_activar: 'Pendiente de activar', vigente: 'Vigente', pendiente: 'Pendiente de inicio', gracia: 'Día de gracia', solo_consulta: 'Vencida · solo consulta' }
const fecha = (valor: string) => new Intl.DateTimeFormat('es-GT', { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(valor + 'T00:00:00Z'))
export function LicenciaAviso() {
  const empresa = obtenerSesion()?.empresaId
  const [aviso, setAviso] = useState<string | null>(null)
  useEffect(() => {
    if (!empresa) return
    const c = new AbortController()
    const cargar = () => { void request<Estado>(`/api/empresas/${empresa}/licencia`, { signal: c.signal }).then(d => { setAviso(d.estado === 'sin_activar' ? null : d.aviso); actualizarModulosLicencia(d.estado === "activacion_pendiente" || d.estado === "invalida" ? [] : d.modulosAcceso ?? d.contrato?.modulos ?? null) }).catch(() => {}) }
    cargar(); const timer = window.setInterval(cargar, 60000)
    return () => { c.abort(); clearInterval(timer) }
  }, [empresa])
  return aviso ? <p role="status" className="message" style={{ margin: '0.75rem 1rem', padding: '1rem', background: '#fff1cb', color: '#533600', borderRadius: '0.75rem' }}>{aviso}</p> : null
}
export default function LicenciasPage() {
  const sesion = obtenerSesion(); const empresa = sesion?.empresaId
  const [datos, setDatos] = useState<Estado | null>(null); const [error, setError] = useState(''); const [archivo, setArchivo] = useState<File | null>(null); const [ocupado, setOcupado] = useState(false); const [exito, setExito] = useState('')
  const url = `/api/empresas/${empresa}/licencia`
  useEffect(() => { if (!empresa) return; const c = new AbortController(); request<Estado>(url, { signal: c.signal }).then(setDatos).catch(e => { if (!c.signal.aborted) setError(e.message) }); return () => c.abort() }, [empresa, url])
  return <main className="app-shell documento-operacion"><header className="topbar"><div><p className="eyebrow">Suscripción por empresa</p><h1>Licencia de Kensei</h1><p>{sesion?.empresas.find(e => e.id === empresa)?.nombre}</p></div></header>
    {error && <p role="alert" className="message error">{error}</p>}{exito && <p role="status">{exito}</p>}
    {datos && <><section className="empresa-form"><h2>{estados[datos.estado] ?? datos.estado}</h2><p>{datos.aviso}</p>{sesion?.esPropietario&&<p><strong>{datos.usuariosActivos}</strong> usuarios activos {sesion?.esPropietario && datos.contrato && <>de <strong>{datos.contrato.usuariosActivos}</strong> contratados · {datos.disponibles} disponibles</>}</p>}
      {sesion?.esPropietario && datos.contrato && <><p role="status"><strong>{datos.estado==='pendiente'?'Vigencia pendiente de inicio':datos.diasRestantes===null?'Consultando vigencia…':datos.diasRestantes===0?'Vence hoy':datos.diasRestantes>0?`${datos.diasRestantes} días de vigencia restantes`:`Venció hace ${Math.abs(datos.diasRestantes)} día(s)`}</strong></p><p>Suscripción {datos.contrato.modalidad} · del {fecha(datos.contrato.desde)} al {fecha(datos.contrato.hasta)}</p><h3>Módulos contratados</h3><ul>{datos.contrato.modulos.map(m => <li key={m}>{nombres[m] ?? m}, con sus reportes</li>)}</ul></>}
      </section>
      {sesion?.esPropietario && <form className="empresa-form" onSubmit={async e => { e.preventDefault(); if (!archivo) return; setError(''); setExito(''); setOcupado(true); try { if (archivo.size > 24000) throw new Error('El archivo supera el tamaño permitido.'); const sobre: unknown = JSON.parse(await archivo.text()); const result = await request<Estado>(url + '/activar', { method: 'POST', body: JSON.stringify(sobre) }); setDatos(result); actualizarModulosLicencia(result.contrato?.modulos ?? null); setArchivo(null); setExito('Licencia activada. Las condiciones ya se aplican en esta empresa.') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo activar la licencia.') } finally { setOcupado(false) } }}><h2>Activar o renovar</h2><p>El propietario de Kensei genera un archivo firmado para el identificador de esta empresa, sus módulos, usuarios y fechas. Selecciona ese archivo y pulsa Validar y activar licencia. Para renovar se emite otro archivo con una revisión superior.</p><p>Identificador de empresa: <code>{empresa}</code></p>{!datos.contrato&&<p>Sin una licencia activada no hay fecha de vencimiento que mostrar.</p>}{!datos.emisorConfigurado && <p>Falta configurar la verificación del emisor antes de activar licencias.</p>}<label>Archivo de licencia<input type="file" accept=".json,application/json" onChange={e => setArchivo(e.target.files?.[0] ?? null)} disabled={ocupado || !datos.emisorConfigurado}/></label><button className="primary-button" disabled={ocupado || !archivo || !datos.emisorConfigurado}>{ocupado ? 'Validando…' : 'Validar y activar licencia'}</button></form>}
    </>}
  </main>
}
