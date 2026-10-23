import type {FiltroReporte} from './AdministrarReportes'
import {useEffect,useState} from 'react'
import {request} from '../../api/client'
import {obtenerSesion} from '../../api/sesion'
import type {Pagina} from '../seguridad/MenuLateral'
import {puede} from '../../api/sesion'
import AccionesReporte from '../../components/AccionesReporte'

type Reporte={id:string;nombre:string;modulo:string;parametros:string[];filtros?:FiltroReporte[]}
export default function CatalogoReportesPage({modulo,navegar}:{modulo:string;navegar?:(pagina:Pagina)=>void}){
 const accesos: {pagina:Pagina;nombre:string;visible:boolean}[]=modulo==='Ventas'?[{pagina:'reporteVentas',nombre:'Ventas por día, semana o mes',visible:puede('ventas.ordenes.ver')}]:modulo==='Compras'?[{pagina:'reporteCompras',nombre:'Compras por día, semana o mes',visible:puede('compras.facturas.ver')}]:modulo==='Inventarios'?[{pagina:'kardex',nombre:'Kardex por artículo',visible:puede('inventario.movimientos.ver')}]:modulo==='Contabilidad'?[{pagina:'libros',nombre:'Libros y estados financieros',visible:puede('contabilidad.asientos.ver')&&puede('contabilidad.cuentas.ver')}]:[]
 const nombreModulo=modulo==='Produccion'?'Producción':modulo==='Administracion'?'Administración':modulo
 const [valores,setValores]=useState<Record<string,string>>({})
 const empresaId=obtenerSesion()?.empresaId
 const [reportes,setReportes]=useState<Reporte[]>([]),[seleccion,setSeleccion]=useState(''),[error,setError]=useState(''),[cargando,setCargando]=useState(true)
 const [filtrar,setFiltrar]=useState(false),[desde,setDesde]=useState(''),[hasta,setHasta]=useState(''),[ruta,setRuta]=useState('')
 const [revision,setRevision]=useState(0)
 useEffect(()=>{const abort=new AbortController();setCargando(true);setError('');setRuta('');setSeleccion('');setReportes([])
  if(!empresaId){setCargando(false);return()=>abort.abort()}
  request<Reporte[]>(`/api/empresas/${empresaId}/reportes/catalogo`,{signal:abort.signal}).then(datos=>{setReportes(datos.filter(r=>r.modulo===modulo));setCargando(false)}).catch(e=>{if(!abort.signal.aborted){setError((e as Error).message);setCargando(false)}})
  return()=>abort.abort()
 },[empresaId,modulo,revision])
 const elegido=reportes.find(r=>r.id===seleccion)
 return <main className="app-shell documento-operacion catalogo-reportes"><header className="topbar"><div><p className="eyebrow">{nombreModulo} / Reportes</p><h1>Catálogo de reportes</h1></div><button type="button" disabled={cargando} onClick={()=>setRevision(v=>v+1)}>Actualizar catálogo</button></header>
 <section className="inicio-panel">{navegar&&accesos.some(a=>a.visible)&&<div className="documento-acciones">{accesos.filter(a=>a.visible).map(a=><button type="button" key={a.pagina} onClick={()=>navegar(a.pagina)}>{a.nombre}</button>)}</div>}{cargando?<p role="status">Cargando reportes…</p>:reportes.length===0?<p>No hay reportes personalizados registrados para tu usuario en este módulo.</p>:<form onSubmit={e=>{e.preventDefault();if(!elegido)return;if(elegido.parametros.length&&filtrar&&(!desde||!hasta||desde>hasta)){setError('Selecciona un rango válido.');return}setError('');const params=new URLSearchParams(elegido.parametros.length&&filtrar?{desde,hasta}:{});for(const f of elegido.filtros??[])if(valores[f.nombre])params.set(f.nombre,valores[f.nombre]);const filtros=params.size?'?'+params:'';setRuta(`/api/empresas/${empresaId}/reportes/catalogo/${encodeURIComponent(elegido.id)}${filtros}`)}}>
 <div className="form-grid"><label>Reporte<select required value={seleccion} onChange={e=>{setSeleccion(e.target.value);setValores({});setRuta('')}}><option value="">Selecciona un reporte</option>{reportes.map(r=><option key={r.id} value={r.id}>{r.nombre}</option>)}</select></label>{elegido?.parametros.length!==0&&<label>Período<select value={filtrar?'Rango':'Todos'} onChange={e=>{setFiltrar(e.target.value==='Rango');setRuta('')}}><option value="Todos">Todas las fechas</option><option value="Rango">Rango de fechas</option></select></label>}{elegido?.parametros.length!==0&&filtrar&&<><label>Desde<input type="date" required value={desde} onChange={e=>{setDesde(e.target.value);setRuta('')}}/></label><label>Hasta<input type="date" required min={desde} value={hasta} onChange={e=>{setHasta(e.target.value);setRuta('')}}/></label></>}{(elegido?.filtros??[]).map(f=><label key={f.nombre}>{f.etiqueta}{f.tipo==='Booleano'?<select required={f.obligatorio} value={valores[f.nombre]??f.predeterminado??''} onChange={e=>{setValores(v=>({...v,[f.nombre]:e.target.value}));setRuta('')}}><option value="">Selecciona</option><option value="true">Sí</option><option value="false">No</option></select>:<input required={f.obligatorio} type={f.tipo==='Fecha'?'date':f.tipo==='Numero'?'number':'text'} step="any" value={valores[f.nombre]??f.predeterminado??''} onChange={e=>{setValores(v=>({...v,[f.nombre]:e.target.value}));setRuta('')}}/>}</label>)}</div>
 <p>{modulo==='Consultas'?'Consultas registradas de la empresa actual.':'Datos de la empresa actual.'} Las fechas inicial y final se incluyen.</p><button type="submit" disabled={!elegido}>Preparar reporte</button></form>}
 {error&&<p role="alert">{error}</p>}{ruta&&elegido&&<AccionesReporte key={ruta} ruta={ruta} titulo={elegido.nombre} correo={false}/>}</section></main>
}
