import {useState} from 'react'
import {request} from '../api/client'
import EnviarCorreo from './EnviarCorreo'
export async function abrirPdfReporte(ruta:string,imprimir:boolean){
 const pdf=await request<{pdfBase64:string;nombre:string}>(ruta)
 const bytes=Uint8Array.from(atob(pdf.pdfBase64),x=>x.charCodeAt(0));const url=URL.createObjectURL(new Blob([bytes],{type:'application/pdf'}))
 if(imprimir){const marco=document.createElement('iframe');marco.title='Impresión del documento';marco.setAttribute('aria-hidden','true');Object.assign(marco.style,{position:'fixed',width:'1px',height:'1px',opacity:'0',border:'0',bottom:'0',right:'0'});marco.onload=()=>window.setTimeout(()=>{try{marco.contentWindow?.focus();marco.contentWindow?.print()}catch{/* El PDF también está disponible para descargar. */}},750);marco.src=url;document.body.appendChild(marco);window.setTimeout(()=>marco.remove(),300000)}else{const link=document.createElement('a');link.href=url;link.download=pdf.nombre;link.click()}
 window.setTimeout(()=>URL.revokeObjectURL(url),300000)
}
export default function AccionesReporte({ruta,titulo,correo=true,disabled=false,etiquetaImprimir='Imprimir',etiquetaDescarga='Descargar PDF'}:{ruta:string;titulo:string;correo?:boolean;disabled?:boolean;etiquetaImprimir?:string;etiquetaDescarga?:string}){
 const [busy,setBusy]=useState(false),[error,setError]=useState('')
 async function generar(imprimir:boolean){if(busy)return;setBusy(true);setError('');try{await abrirPdfReporte(ruta,imprimir)}catch(e){setError((e as Error).message)}finally{setBusy(false)}}
 return <div className="documento-acciones" data-acciones-frx><button type="button" disabled={disabled||busy} onClick={()=>void generar(true)}>{busy?'Preparando PDF…':etiquetaImprimir}</button><button type="button" disabled={disabled||busy} onClick={()=>void generar(false)}>{etiquetaDescarga}</button>{correo&&!disabled&&<EnviarCorreo titulo={titulo} reportePdfRuta={ruta}/>}{error&&<p role="alert">{error}</p>}</div>
}
