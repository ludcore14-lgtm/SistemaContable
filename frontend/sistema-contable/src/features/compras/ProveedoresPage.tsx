import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import ConsultaCriterios from '../../components/ConsultaCriterios'
import { consultarClientes } from '../ventas/criteriosConsulta'
import type { CriteriosCliente } from '../ventas/criteriosConsulta'
import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
type Proveedor = { id: string; codigo: string; nombre: string; identificacion: string | null; monedaPreferida: string; correo: string | null; telefono: string | null; direccion: string | null; activo: boolean; version: string; creadoPor: string; actualizadoPor: string | null }
const vacio = { codigo: '', nombre: '', identificacion: '', monedaPreferida: 'GTQ', correo: '', telefono: '', direccion: '', activo: true }
export default function ProveedoresPage() {
 const base = `/api/empresas/${obtenerSesion()?.empresaId}/proveedores`
 const [rows,setRows]=useState<Proveedor[]>([]);const [version,setVersion]=useState(0)
 const [form,setForm]=useState(vacio);const [edit,setEdit]=useState<Proveedor|null>(null);const [abierto,setAbierto]=useState(false)
 const [error,setError]=useState('');const [busy,setBusy]=useState(false);const [consulta,setConsulta]=useState<CriteriosCliente|null>(null)
 useEffect(()=>{const c=new AbortController();request<Proveedor[]>(base,{signal:c.signal}).then(x=>{if(!c.signal.aborted)setRows(x)}).catch(e=>{if(!c.signal.aborted)setError(e.message)});return()=>c.abort()},[base,version])
 function abrir(row: Proveedor|null){setEdit(row);setForm(row?{codigo:row.codigo,nombre:row.nombre,identificacion:row.identificacion??'',monedaPreferida:row.monedaPreferida,correo:row.correo??'',telefono:row.telefono??'',direccion:row.direccion??'',activo:row.activo}:vacio);setError('');setAbierto(true)}
 async function guardar(e:React.FormEvent){e.preventDefault();if(busy)return;setBusy(true);setError('');try{await request(base+(edit?'/'+edit.id:''),{method:edit?'PUT':'POST',body:JSON.stringify({...form,identificacion:form.identificacion.trim()||null,correo:form.correo.trim()||null,telefono:form.telefono.trim()||null,direccion:form.direccion.trim()||null,version:edit?.version})});setAbierto(false);setVersion(v=>v+1)}catch(e){setError(e instanceof Error?e.message:'No se pudo guardar.')}finally{setBusy(false)}}
 return <main className="app-shell documento-operacion"><header className="topbar"><div><p className="eyebrow">Compras</p><h1>Proveedores</h1><p>Datos de proveedores y moneda preferida para futuras compras.</p></div>{puede('compras.proveedores.crear')&&<button disabled={busy} onClick={()=>abrir(null)}>Nuevo proveedor</button>}</header>
 {error&&<p role="alert" className="message error">{error}</p>}
 {abierto&&<ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={true}><form className="empresa-list" onSubmit={e=>void guardar(e)}><h2>{edit?'Editar proveedor':'Nuevo proveedor'}</h2><fieldset disabled={busy}><div className="form-grid">
 <label>Código<input readOnly value={edit?.codigo??"Se asignará automáticamente al guardar"}/></label>
 <label>Nombre o razón social<input required maxLength={200} value={form.nombre} onChange={e=>setForm({...form,nombre:e.target.value})}/></label>
 <label>NIT o identificación (opcional)<input maxLength={40} value={form.identificacion} onChange={e=>setForm({...form,identificacion:e.target.value})}/></label>
 <label>Moneda preferida<select value={form.monedaPreferida} onChange={e=>setForm({...form,monedaPreferida:e.target.value})}><option>GTQ</option><option>USD</option></select></label>
 <label>Correo (opcional)<input type="email" maxLength={200} value={form.correo} onChange={e=>setForm({...form,correo:e.target.value})}/></label>
 <label>Teléfono (opcional)<input maxLength={40} value={form.telefono} onChange={e=>setForm({...form,telefono:e.target.value})}/></label>
 <label>Dirección (opcional)<input maxLength={400} value={form.direccion} onChange={e=>setForm({...form,direccion:e.target.value})}/></label>
 <label><input type="checkbox" checked={form.activo} onChange={e=>setForm({...form,activo:e.target.checked})}/>Activo</label></div>
 <p>La moneda es una preferencia. El proveedor puede operar en quetzales y dólares. La identificación se guarda como referencia, sin validación ante SAT.</p>
 <button type="submit">{busy?'Guardando…':'Guardar proveedor'}</button><button type="button" onClick={()=>setAbierto(false)}>Cancelar</button></fieldset></form></ModalFormulario>}
 <section className="empresa-list"><ConsultaCriterios entidad="Proveedor" consultar={setConsulta}/><button disabled={busy} onClick={()=>setVersion(v=>v+1)}>Actualizar lista</button>
 {!consulta&&<p>Completa los campos y pulsa Consultar para ver los registros.</p>}{consulta&&<p role="status">{consultarClientes(rows,consulta).length} registros encontrados.</p>}<div className="table-wrap"><table><thead><tr><th>Código</th><th>Nombre</th><th>Identificación</th><th>Moneda</th><th>Estado</th><th>Auditoría</th><th>Acciones</th></tr></thead><tbody>{(consulta?consultarClientes(rows,consulta):[]).map(x=><tr key={x.id}><td>{x.codigo}</td><td>{x.nombre}</td><td>{x.identificacion??'—'}</td><td>{x.monedaPreferida}</td><td>{x.activo?'Activo':'Inactivo'}</td><td>{x.actualizadoPor??x.creadoPor}</td><td>{puede('compras.proveedores.editar')&&<button disabled={busy} onClick={()=>abrir(x)}>Editar {x.codigo}</button>}</td></tr>)}</tbody></table></div>{rows.length===0&&<p>Todavía no hay proveedores registrados.</p>}</section></main>
}
