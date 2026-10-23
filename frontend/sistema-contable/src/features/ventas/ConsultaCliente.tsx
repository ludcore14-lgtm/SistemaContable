import { useState } from 'react'
import { consultarClientes, criteriosVacios } from './criteriosConsulta'
import type { CriteriosCliente } from './criteriosConsulta'
import type { ClienteBuscable } from './buscarCliente'
import './consultaCliente.css'
type ClienteSeleccionable = ClienteBuscable & { id: string; monedaPreferida?: string; condicionPago?: string; diasCredito?: number }
export default function ConsultaCliente<T extends ClienteSeleccionable>({ clientes, seleccionado, nombreExistente, seleccionar, exigirCriterio=false, entidad = 'Cliente' }: { clientes: T[]; seleccionado: string; nombreExistente?: string; seleccionar: (cliente: T) => void; exigirCriterio?:boolean; entidad?: 'Cliente' | 'Proveedor' }) {
 const plural = entidad === 'Proveedor' ? 'proveedores' : 'clientes'
 const [abierto, setAbierto] = useState(!seleccionado)
 const [criterios, setCriterios] = useState<CriteriosCliente>({ ...criteriosVacios })
 const [consultados, setConsultados] = useState<CriteriosCliente | null>(null)
 const [pagina, setPagina] = useState(0)
 const actual = clientes.find(c => c.id === seleccionado)
 const resultados = consultados ? consultarClientes(clientes, consultados) : []
 const campos: { campo: keyof CriteriosCliente; etiqueta: string }[] = [
  { campo: 'codigo', etiqueta: 'Código' },
  { campo: 'primerNombre', etiqueta: 'Primer nombre' },
  { campo: 'segundoNombre', etiqueta: 'Segundo nombre' },
  { campo: 'primerApellido', etiqueta: 'Primer apellido' },
  { campo: 'segundoApellido', etiqueta: 'Segundo apellido' },
  { campo: 'nombre', etiqueta: 'Nombre completo o razón social' },
  { campo: 'nit', etiqueta: 'NIT / identificación' },
  { campo: 'numeroIdentificacion', etiqueta: 'Número de DPI o pasaporte' },
 ]
 function consultar() { if(exigirCriterio&&!Object.values(criterios).some(v=>v.trim()))return; setConsultados({ ...criterios }); setPagina(0) }
 return <section className="consulta-cliente" aria-label={`Consulta de ${plural}`}>
 <h3>{entidad}</h3>
 {seleccionado && <div className="cliente-elegido"><strong>{actual ? `${actual.codigo} · ${actual.nombre}` : nombreExistente ?? 'Registro no disponible'}</strong>{actual && <p>{actual.identificacion ? `NIT ${actual.identificacion}` : 'Sin NIT'}{actual.numeroIdentificacion && ` · ${actual.tipoIdentificacion} ${actual.numeroIdentificacion}`} · {entidad === 'Proveedor' ? `Moneda ${actual.monedaPreferida ?? '—'}` : actual.condicionPago === 'Credito' ? `Crédito ${actual.diasCredito} días` : 'Contado'}</p>}</div>}
 {!abierto && <button type="button" onClick={() => setAbierto(true)}>Consultar / Cambiar {entidad.toLowerCase()}</button>}
 {abierto && <div onKeyDown={e => { if (e.key === 'Enter' && (e.target instanceof HTMLInputElement || e.target instanceof HTMLSelectElement)) { e.preventDefault(); consultar() } }}>
 <p>Completa uno o varios campos y pulsa Consultar. {exigirCriterio?'Ingresa al menos un código, nombre o identificación.':`Con los campos vacíos podrás consultar todos los ${plural}.`}</p>
 <div className="consulta-cliente-campos">{campos.filter(c=>entidad==='Cliente'||['codigo','nombre','nit'].includes(c.campo)).map(({ campo, etiqueta }) => <label key={campo}>{etiqueta}<input maxLength={200} value={criterios[campo]} onChange={e => { setCriterios({ ...criterios, [campo]: e.target.value }); setConsultados(null) }}/></label>)}
 {entidad==='Cliente'&&<label>Tipo de identificación<select value={criterios.tipoIdentificacion} onChange={e => { setCriterios({ ...criterios, tipoIdentificacion: e.target.value }); setConsultados(null) }}><option value="">Cualquiera</option><option>DPI</option><option>Pasaporte</option></select></label>}</div>
 <div className="consulta-cliente-acciones"><button type="button" disabled={exigirCriterio&&!Object.values(criterios).some(v=>v.trim())} onClick={consultar}>Consultar</button><button type="button" onClick={() => { setCriterios({ ...criteriosVacios }); setConsultados(null); setPagina(0) }}>Limpiar campos</button>{seleccionado && <button type="button" onClick={() => setAbierto(false)}>Volver al documento</button>}</div>
 {consultados && <div><p role="status">{resultados.length ? `${resultados.length} ${plural} encontrados. Selecciona el que corresponde.` : `No se encontraron ${plural} con esos datos. Revisa los campos de consulta.`}</p>
 {resultados.length > 0 && <><div className="table-wrap"><table><thead><tr><th>Código</th><th>Nombre / razón social</th><th>NIT / identificación</th>{entidad==='Cliente'&&<th>DPI / pasaporte</th>}<th>{entidad==='Cliente'?'Condición':'Moneda'}</th><th>Acción</th></tr></thead><tbody>{resultados.slice(pagina * 20, (pagina + 1) * 20).map(c => <tr key={c.id}><td>{c.codigo}</td><td>{c.nombre}</td><td>{c.identificacion ?? '—'}</td>{entidad==='Cliente'&&<td>{c.numeroIdentificacion ? `${c.tipoIdentificacion} ${c.numeroIdentificacion}` : '—'}</td>}<td>{entidad==='Proveedor'?c.monedaPreferida??'—':c.condicionPago === 'Credito' ? `Crédito ${c.diasCredito} días` : 'Contado'}</td><td><button type="button" onClick={() => { seleccionar(c); setAbierto(false) }}>Seleccionar {c.codigo}</button></td></tr>)}</tbody></table></div>
 {resultados.length > 20 && <div className="consulta-cliente-acciones"><button type="button" disabled={pagina === 0} onClick={() => setPagina(p => p - 1)}>Anterior</button><span>Página {pagina + 1} de {Math.ceil(resultados.length / 20)}</span><button type="button" disabled={(pagina + 1) * 20 >= resultados.length} onClick={() => setPagina(p => p + 1)}>Siguiente</button></div>}</>}
 </div>}
 </div>}
 </section>
}

