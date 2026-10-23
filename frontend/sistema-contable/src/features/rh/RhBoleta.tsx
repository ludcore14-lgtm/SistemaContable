import {useEffect,useState} from 'react'
import {request} from '../../api/client'
import {puede} from '../../api/sesion'
import AccionesReporte from '../../components/AccionesReporte'
type Envio={id:string;destinatario:string;estado:string;error:string;enviadoUtc:string|null}
export default function RhBoleta({ruta,version,nombre}:{ruta:string;version:string;nombre:string}){
 const [datos,setDatos]=useState<{correo:string;envios:Envio[]}|null>(null),[error,setError]=useState(''),[busy,setBusy]=useState(false),[revision,setRevision]=useState(0)
 useEffect(()=>{const c=new AbortController();void request<{correo:string;envios:Envio[]}>(ruta+'/envios',{signal:c.signal}).then(setDatos).catch(e=>{if(!c.signal.aborted)setError((e as Error).message)});return()=>c.abort()},[ruta,revision])
 const bloqueado=datos?.envios.some(e=>['Pendiente','Procesando','Enviado','Revisar'].includes(e.estado))
 async function enviar(){if(busy||!datos?.correo)return;if(!window.confirm('¿Enviar la boleta de '+nombre+' a '+datos.correo+'?'))return;setBusy(true);setError('');try{await request(ruta+'/enviar',{method:'POST',body:JSON.stringify({version})});setRevision(v=>v+1)}catch(e){setError((e as Error).message)}finally{setBusy(false)}}
 return <div><AccionesReporte ruta={ruta} titulo={'Boleta de '+nombre} correo={false}/><p>Correo del empleado: {datos?.correo||'Sin registrar'}</p>{puede('rh.nomina.editar')&&<button disabled={busy||!datos?.correo||bloqueado} onClick={()=>void enviar()}>{busy?'Programando…':'Enviar boleta por correo'}</button>}<button onClick={()=>setRevision(v=>v+1)}>Actualizar estado del envío</button>{datos?.envios.map(e=><p key={e.id} role="status">{e.estado} · {e.destinatario}{e.enviadoUtc?' · '+new Date(e.enviadoUtc).toLocaleString():''}{e.error?' · '+e.error:''}</p>)}{datos?.envios.some(e=>e.estado==='Enviado')&&<small>Enviado significa aceptado por el servidor de correo; no confirma lectura ni firma del empleado.</small>}{error&&<p role="alert">{error}</p>}</div>
}
