import {useState} from 'react'
import {request} from '../../api/client'
type Resultado={empleadoId:string;nombre:string;estado:string;motivo:string}
type Resumen={total:number;programados:number;omitidos:number;resultados:Resultado[]}
export default function RhBoletasMasivo({ruta,version,total,actualizar}:{ruta:string;version:string;total:number;actualizar:()=>void}){
 const [busy,setBusy]=useState(false),[resumen,setResumen]=useState<Resumen|null>(null),[error,setError]=useState('')
 async function enviar(){if(busy||!window.confirm('¿Programar las boletas de los '+total+' empleados de esta nómina? Cada persona recibirá solo su propia boleta en su correo registrado. Se omitirán los envíos existentes y los correos inválidos.'))return;setBusy(true);setError('');setResumen(null);try{const r=await request<Resumen>(ruta,{method:'POST',body:JSON.stringify({version})});setResumen(r);actualizar()}catch(e){setError((e as Error).message)}finally{setBusy(false)}}
 return <section><h3>Entrega de boletas</h3><p>Envía un correo separado a cada empleado de esta nómina, con su propia boleta adjunta. Puedes volver a intentar tras corregir los correos faltantes; las boletas enviadas o pendientes se omiten.</p><div className="rh-acciones"><button disabled={busy||total===0} onClick={()=>void enviar()}>{busy?'Preparando boletas…':'Enviar todas las boletas'}</button></div>{resumen&&<><p role="status">{resumen.programados} programadas · {resumen.omitidos} omitidas · {resumen.total} empleados. Consulta el estado de entrega de cada empleado más abajo.</p><details><summary>Ver resultado por empleado</summary><ul>{resumen.resultados.map(r=><li key={r.empleadoId}>{r.nombre}: {r.estado}. {r.motivo}</li>)}</ul></details></>}{error&&<p role="alert">{error}</p>}</section>
}
