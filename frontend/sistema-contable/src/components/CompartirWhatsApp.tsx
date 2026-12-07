import {useEffect,useRef,useState} from 'react'
import {request} from '../api/client'
import ModalOperacion from './ModalOperacion'

export default function CompartirWhatsApp({titulo,ruta,reporte}:{titulo:string;ruta?:string;reporte?:()=>HTMLElement|null}){
 const [abierto,setAbierto]=useState(false),[archivo,setArchivo]=useState<File|null>(null),[ocupado,setOcupado]=useState(false),[error,setError]=useState(''),[aviso,setAviso]=useState('')
 const enlace=useRef(''),solicitud=useRef(0)
 const [enlaceDescarga,setEnlaceDescarga]=useState('')
 function liberar(){if(enlace.current)URL.revokeObjectURL(enlace.current);enlace.current='';setEnlaceDescarga('')}
 useEffect(()=>()=>{solicitud.current++;if(enlace.current)URL.revokeObjectURL(enlace.current)},[])
 function cerrar(){solicitud.current++;liberar();setArchivo(null);setAbierto(false);setOcupado(false)}
 async function preparar(){
  const turno=++solicitud.current
  liberar();setArchivo(null);setAbierto(true);setOcupado(true);setError('');setAviso('')
  try{
   let base64='',nombre=titulo
   if(ruta){const pdf=await request<{pdfBase64:string;nombre?:string}>(ruta);base64=pdf.pdfBase64;nombre=pdf.nombre||titulo}
   else{
    const nodo=reporte?.();if(!nodo)throw new Error('El documento no está disponible.')
    const {default:html2pdf}=await import('html2pdf.js')
    const resultado=await html2pdf().set({margin:12,html2canvas:{scale:1.5,useCORS:false,onclone:(doc:Document)=>{doc.querySelectorAll<HTMLElement>('.encabezado-impresion').forEach(e=>{e.style.display='block'})}},jsPDF:{unit:'mm',format:'a4',orientation:'portrait'},pagebreak:{mode:['css','legacy']}}).from(nodo).outputPdf('datauristring')
    base64=String(resultado).split(',')[1]
   }
   const bytes=Uint8Array.from(atob(base64),c=>c.charCodeAt(0))
   if(!bytes.length)throw new Error('No se pudo generar el PDF.')
   nombre=Array.from(nombre,c=>c.charCodeAt(0)<32||'<>:"/\\|?*'.includes(c)?'_':c).join('').replace(/\.pdf$/i,'').slice(0,140).trim()||'Documento'
   const pdf=new File([bytes],nombre+'.pdf',{type:'application/pdf'})
   if(turno!==solicitud.current)return
   enlace.current=URL.createObjectURL(pdf);setEnlaceDescarga(enlace.current);setArchivo(pdf)
  }catch(e){if(turno===solicitud.current)setError((e as Error).message)}finally{if(turno===solicitud.current)setOcupado(false)}
 }
 let permiteCompartir=false
 try{permiteCompartir=!!archivo&&!!navigator.canShare?.({files:[archivo]})&&!!navigator.share}catch{ /* Se ofrecen las opciones manuales. */ }
 async function compartir(){
  if(!archivo)return
  setError('');setAviso('')
  try{await navigator.share({files:[archivo],title:titulo});setAviso('Documento compartido con la aplicación seleccionada.')}catch(e){if((e as Error).name!=='AbortError')setError('No se pudo abrir el selector. Descarga el PDF y adjúntalo en WhatsApp.')}
 }
 return <><button type="button" onClick={()=>void preparar()}>Compartir por WhatsApp</button>{abierto&&<ModalOperacion titulo="Compartir documento por WhatsApp" cerrar={cerrar}>
  {ocupado&&<p role="status">Preparando PDF…</p>}
  {error&&<p role="alert">{error}</p>}
  {!ocupado&&!archivo&&<button type="button" onClick={()=>void preparar()}>Volver a preparar PDF</button>}
  {archivo&&<><p>Documento: <strong>{archivo.name}</strong></p>
   {permiteCompartir&&<><p>Abre el selector y elige WhatsApp y el destinatario. Revisa el documento antes de enviarlo.</p><button type="button" onClick={()=>void compartir()}>Compartir PDF</button></>}
   <p>También puedes descargar el PDF, abrir WhatsApp y adjuntarlo con el clip como documento. Abrir WhatsApp no adjunta el archivo automáticamente.</p>
   <div className="documento-acciones" style={{display:'flex',gap:16,flexWrap:'wrap'}}><a href={enlaceDescarga} download={archivo.name}>1. Descargar PDF</a><a href="https://wa.me/?text=Te%20comparto%20un%20documento%20de%20Kensei." target="_blank" rel="noopener noreferrer">2. Abrir WhatsApp</a></div>
   {aviso&&<p role="status">{aviso}</p>}
  </>}
 </ModalOperacion>}</>
}
