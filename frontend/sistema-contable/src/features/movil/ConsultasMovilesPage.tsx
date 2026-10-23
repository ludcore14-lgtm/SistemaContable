import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
import IconoModulo from '../../components/IconoModulo'
import type { Pagina } from '../seguridad/MenuLateral'
import { leerVentas } from '../ventas/importesVenta'
type Fila = Record<string, unknown>
type Modulo = {titulo:string; permiso:string; ruta:string; icono:Pagina; campos: [string,string][]; lista?:string; paginado?:boolean}
const modulos: Modulo[] = [
 {titulo:'Ventas',permiso:'ventas.ordenes.ver',ruta:'facturacion-venta',icono:'facturacionVenta',campos:[['numero','Factura'],['fecha','Fecha'],['vencimiento','Vencimiento'],['datos.cliente','Cliente'],['datos.moneda','Moneda'],['total','Total'],['estado','Estado'],['estadoEntrega','Entrega']]},
 {titulo:'Compras',permiso:'compras.facturas.ver',ruta:'facturas-compra',icono:'facturasCompra',paginado:true,campos:[['referencia','Referencia'],['proveedorNombre','Proveedor'],['fecha','Fecha'],['vencimiento','Vencimiento'],['moneda','Moneda'],['total','Total'],['pagado','Pagado'],['saldoPendiente','Saldo pendiente'],['anulada','Anulada']]},
 {titulo:'Cobros',permiso:'ventas.cobros.ver',ruta:'cobros-venta',icono:'cobrosVenta',campos:[['numero','Factura'],['cliente','Cliente'],['vencimiento','Vencimiento'],['moneda','Moneda'],['total','Total'],['pagado','Cobrado'],['saldo','Saldo pendiente']]},
 {titulo:'Pagos',permiso:'compras.pagos.ver',ruta:'pagos-proveedor',icono:'pagosProveedor',paginado:true,campos:[['proveedorNombre','Proveedor'],['factura','Factura'],['fecha','Fecha'],['referencia','Referencia'],['moneda','Moneda'],['importe','Importe'],['metodo','Método'],['usuario','Registrado por']]},
 {titulo:'Producción',permiso:'produccion.ver',ruta:'produccion',icono:'produccion',campos:[['numero','Orden'],['recetaNombre','Receta'],['cantidad','Cantidad'],['estado','Estado'],['costoTotal','Costo total GTQ'],['usuario','Registrado por']]},
 {titulo:'Calendario y recordatorios',permiso:'agenda.ver',ruta:'agenda',icono:'agenda',campos:[['titulo','Evento'],['tipo','Tipo'],['fecha','Fecha'],['hora','Inicio'],['fin','Fin'],['responsable','Responsable'],['contacto','Contacto'],['notas','Notas'],['estado','Estado']]},
 {titulo:'Citas',permiso:'consultas.ver',ruta:'consultas',lista:'citas',icono:'consultas',campos:[['pacienteNombre','Paciente'],['fecha','Fecha'],['hora','Inicio'],['fin','Fin'],['responsable','Profesional'],['estado','Estado']]},
 {titulo:'Pacientes y recetario',permiso:'consultas.ver',ruta:'consultas',lista:'pacientes',icono:'consultas',campos:[['nombre','Paciente'],['contacto','Contacto'],['responsable','Responsable'],['identificacion','Identificación'],['nacimiento','Nacimiento'],['especie','Descripción']]},
]
function valor(fila:Fila,clave:string):string { const v = clave.split('.').reduce<unknown>((o,k) => o && typeof o === 'object' ? (o as Fila)[k] : undefined,fila); return v == null ? '—' : typeof v === 'boolean' ? (v?'Sí':'No') : typeof v === 'object' ? '—' : String(v) }
function campos(fila:Fila,lista:[string,string][]) { return <dl>{lista.map(([clave,titulo]) => <div key={clave}><dt>{titulo}</dt><dd>{valor(fila,clave)}</dd></div>)}</dl> }
function Expediente({id,empresa}:{id:string;empresa:string}) {
 const [historial,setHistorial] = useState<Fila[]|null>(null), [error,setError] = useState(''), [cargando,setCargando] = useState(false)
 async function abrir() { if (!puede('consultas.ver') || cargando) return; setCargando(true);setError('');try {setHistorial(await request<Fila[]>(`/api/empresas/${empresa}/consultas/pacientes/${id}`))} catch(e){setError(e instanceof Error?e.message:'No se pudo consultar')} finally{setCargando(false)} }
 return <section><button onClick={() => void abrir()} disabled={cargando}>{cargando?'Consultando…':'Consultar historial y recetario'}</button>{error&&<p role="alert">{error}</p>}{historial?.length===0&&<p>No hay consultas registradas.</p>}{historial?.map((f,i) => <article className="movil-registro" key={String(f.id??i)}>{campos(f,[['fecha','Fecha'],['profesional','Profesional'],['motivo','Motivo'],['hallazgos','Evaluación'],['indicaciones','Indicaciones'],['recetario','Recetario'],...(puede('consultas.optica')?[['graduacion','Graduación y lentes'] as [string,string]]:[])])}</article>)}</section>
}
function Lista({modulo,volver}:{modulo:Modulo;volver:()=>void}) {
 const empresa=obtenerSesion()?.empresaId, [filas,setFilas]=useState<Fila[]>([]), [error,setError]=useState(''), [cargando,setCargando]=useState(true),[buscar,setBuscar]=useState(''),[pagina,setPagina]=useState(1),[total,setTotal]=useState(0),[revision,setRevision]=useState(0),[mes,setMes]=useState(() => {const d=new Date();return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}`})
 useEffect(() => {
  if(!empresa || !puede(modulo.permiso)) return
  const abort = new AbortController()
  let query=modulo.paginado?`?pagina=${pagina}`:''
  if(modulo.ruta==='agenda'){const [y,m]=mes.split('-').map(Number);const fin=new Date(y,m,0).getDate();query=`?desde=${mes}-01&hasta=${mes}-${fin}`}
  void request<unknown>(`/api/empresas/${empresa}/${modulo.ruta}${query}`,{signal:abort.signal},texto=>leerVentas<unknown>(texto.replace(/("(?:costoTotal|costoUnitario|saldoPendiente|acreditado)"\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)/g, '$1"$2"'))).then(datos => {
   if(abort.signal.aborted)return
   const objeto=datos as Fila;const lista=Array.isArray(datos)?datos:objeto[modulo.lista??'items'];let items=Array.isArray(lista)?lista as Fila[]:[]
   if(modulo.lista==='citas' && Array.isArray(objeto.pacientes)){const pacientes=objeto.pacientes as Fila[];items=items.map(f=>({...f,pacienteNombre:pacientes.find(p=>p.id===f.pacienteId)?.nombre??'Paciente'}))}
   setFilas(items);setTotal(typeof objeto.total==='number'?objeto.total:items.length);setError('');setCargando(false)
  }).catch(e=>{if(!abort.signal.aborted){setError(e instanceof Error?e.message:'No se pudo consultar');setCargando(false)}})
  return()=>abort.abort()
 },[empresa,modulo,pagina,revision,mes])
 const permitida=puede(modulo.permiso)
 const encontradas=filas.filter(f=>modulo.campos.some(([k])=>valor(f,k).toLocaleLowerCase().includes(buscar.toLocaleLowerCase())))
 const visibles=modulo.paginado?encontradas:encontradas.slice((pagina-1)*20,pagina*20)
 const paginas=modulo.paginado?Math.ceil(total/50):Math.ceil(encontradas.length/20)
 return <><div className="movil-cabecera"><h1>{modulo.titulo}</h1><button onClick={volver}>Volver</button></div>{!permitida?<p>No tienes permiso para consultar este módulo.</p>:<>
 <div className="movil-filtros"><label>Buscar {modulo.paginado?'en esta página':''}<input value={buscar} onChange={e=>{setBuscar(e.target.value);if(!modulo.paginado)setPagina(1)}} placeholder="Nombre, referencia, fecha o estado"/></label>{modulo.ruta==='agenda'&&<label>Mes<input type="month" min="2000-01" max="2100-12" value={mes} onChange={e=>{if(e.target.value){setMes(e.target.value);setPagina(1);setCargando(true)}}}/></label>}<button onClick={()=>{setCargando(true);setRevision(x=>x+1)}}>Actualizar</button></div>
 {error&&<p role="alert">{error}</p>}{cargando?<p role="status">Consultando…</p>:<><p>{encontradas.length} resultados {modulo.paginado?'en esta página':''} · Solo consulta</p><div className="movil-lista">{visibles.map((fila,i)=><article className="movil-registro" key={String(fila.id??i)}>{campos(fila,modulo.campos)}{modulo.lista==='pacientes'&&empresa&&typeof fila.id==='string'&&<Expediente id={fila.id} empresa={empresa}/>}</article>)}{!visibles.length&&<p>No hay registros para mostrar.</p>}</div><div className="movil-filtros"><button disabled={pagina<=1} onClick={()=>{setPagina(p=>p-1);setCargando(!!modulo.paginado)}}>Anterior</button><span>Página {pagina} de {Math.max(1,paginas)}</span><button disabled={pagina>=paginas} onClick={()=>{setPagina(p=>p+1);setCargando(!!modulo.paginado)}}>Siguiente</button></div></>}
 </>}</>
}
export default function ConsultasMovilesPage(){
 const [seleccion,setSeleccion]=useState<Modulo|null>(null)
 return <main className="app-shell documento-operacion">{seleccion?<Lista key={seleccion.titulo} modulo={seleccion} volver={()=>setSeleccion(null)}/>:<><p className="eyebrow">KENSEI ERP</p><h1>Consultas móviles</h1><p>Consulta tu empresa desde el teléfono. Aquí no se crean ni modifican registros.</p><div className="movil-tarjetas">{modulos.filter(m=>puede(m.permiso)).map(m=><button key={m.titulo} onClick={()=>setSeleccion(m)}><IconoModulo pagina={m.icono}/><strong>{m.titulo}</strong></button>)}</div>{!modulos.some(m=>puede(m.permiso))&&<p>El administrador debe asignarte permisos de consulta.</p>}</>}</main>
}
