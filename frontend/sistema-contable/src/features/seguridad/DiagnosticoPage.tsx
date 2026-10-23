import {useEffect,useState} from 'react'
import {request} from '../../api/client'
import {obtenerSesion} from '../../api/sesion'
declare const __KENSEI_BUILD__:string
type Resultado={fechaUtc:string;versionApi:string;codigo:string;referencia:string;servicios:{nombre:string;estado:string;detalle:string}[]}
export default function DiagnosticoPage(){
 const [datos,setDatos]=useState<Resultado|null>(null),[busy,setBusy]=useState(false),[fallo,setFallo]=useState(false),[copiado,setCopiado]=useState('')
 const [revision,setRevision]=useState(0)
 const permitido=!!obtenerSesion()?.esSuperUsuario
 useEffect(()=>{if(!permitido)return;const controller=new AbortController();const timer=setTimeout(()=>controller.abort(),12000);setBusy(true);setFallo(false);setDatos(null);setCopiado('');request<Resultado>('/api/diagnostico',{signal:controller.signal}).then(setDatos).catch(()=>{if(!cancelado)setFallo(true)}).finally(()=>{clearTimeout(timer);if(!cancelado)setBusy(false)});let cancelado=false;return()=>{cancelado=true;clearTimeout(timer);controller.abort()}},[revision,permitido])
 if(!permitido)return <main className="app-shell"><p>Esta pantalla está disponible para el superusuario.</p></main>
 const build=typeof __KENSEI_BUILD__==='undefined'?'Desarrollo':__KENSEI_BUILD__
 const codigo=datos?.codigo??(fallo?'KNS-DIAG-API-001':'Pendiente')
 const resumen=['KENSEI · Diagnóstico',`Código: ${codigo}`,`Revisión: ${datos?.fechaUtc??'Sin respuesta del servidor'}`,`Referencia: ${datos?.referencia??'Sin referencia'}`,`Versión del servidor: ${datos?.versionApi??'No disponible'}`,`Compilación de pantalla: ${build}`,...(datos?.servicios.map(s=>`${s.nombre}: ${s.estado}`)??[])].join('\n')
 return <main className="app-shell documento-operacion"><header className="topbar"><div><p className="eyebrow">Administración / Soporte</p><h1>Diagnóstico del sistema</h1></div><button type="button" disabled={busy} onClick={()=>setRevision(v=>v+1)}>{busy?'Revisando…':'Revisar nuevamente'}</button></header>
 <section className="inicio-panel"><h2>Estado de la instalación</h2><p>Esta revisión consulta la conexión y los archivos base. No modifica información ni envía datos a soporte.</p>{busy&&<p role="status">Comprobando servicios…</p>}{fallo&&<p role="alert">No se pudo obtener el diagnóstico. Comprueba la conexión con el equipo servidor y que KENSEI esté iniciado. Si tu sesión venció, vuelve a iniciar sesión.</p>}
 <dl><dt>Compilación de la pantalla</dt><dd>{build}</dd><dt>Versión del servidor</dt><dd>{datos?.versionApi??'No disponible'}</dd><dt>Última revisión</dt><dd>{datos?new Date(datos.fechaUtc).toLocaleString():'Sin completar'}</dd><dt>Código para soporte</dt><dd><strong>{codigo}</strong></dd></dl>
 {datos&&<div className="form-grid">{datos.servicios.map(s=><article className="inicio-panel" key={s.nombre}><h3>{s.nombre}</h3><strong>{s.estado}</strong><p>{s.detalle}</p></article>)}</div>}
 <p>El correo, FEL y otros servicios externos no se prueban desde esta pantalla.</p></section>
 <section className="inicio-panel"><h2>Resumen para soporte</h2><p>Puedes copiarlo y compartirlo. No incluye usuarios, empresas, contraseñas, consultas SQL, direcciones del servidor ni datos de documentos.</p><label style={{display:'block'}}>Resumen<textarea readOnly value={resumen} rows={10} style={{display:'block',width:'100%',boxSizing:'border-box'}}/></label><button type="button" disabled={busy||(!datos&&!fallo)} onClick={()=>{void (async()=>{try{await navigator.clipboard.writeText(resumen);setCopiado('Resumen copiado.')}catch{setCopiado('Selecciona el resumen y cópialo con Ctrl+C. Tu navegador no permite copiar automáticamente en esta conexión.')}})()}}>Copiar resumen</button>{copiado&&<p role="status">{copiado}</p>}</section></main>
}
