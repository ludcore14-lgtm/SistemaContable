import { useEffect,useRef,useState,useId } from 'react'
import type { ReactNode } from 'react'
import './modalOperacion.css'
import EnviarCorreo from './EnviarCorreo'
import AccionesReporte from './AccionesReporte'
export default function ModalOperacion({titulo,cerrar,children,clase='',correoPacienteId,correoClienteCodigo,correoReportePdf,correoDestinatario}:{titulo:string;cerrar:()=>void;children:ReactNode;clase?:string;correoPacienteId?:string;correoClienteCodigo?:string;correoReportePdf?:string;correoDestinatario?:string}){
 const tituloId=useId()
 const [tieneReporte,setTieneReporte]=useState(false)
 const ref=useRef<HTMLDialogElement>(null)
 const [cerrando,setCerrando]=useState(false)
 const cierreTimer=useRef<ReturnType<typeof setTimeout>|null>(null)
 useEffect(()=>()=>{if(cierreTimer.current)clearTimeout(cierreTimer.current)},[])
 function cerrarAnimado(){if(cerrando)return;if(window.matchMedia('(prefers-reduced-motion: reduce)').matches){cerrar();return}setCerrando(true);cierreTimer.current=setTimeout(()=>{setCerrando(false);cerrar()},230)}
 useEffect(()=>{
  const node=ref.current
  node?.showModal()
  const detectar=()=>setTieneReporte(!!node?.querySelector('.reporte-imprimible'))
  const timer=window.setTimeout(detectar,0)
  const observador=new MutationObserver(detectar);if(node)observador.observe(node,{childList:true,subtree:true})
  let copia:HTMLElement|null=null
  function limpiar(){copia?.remove();copia=null}
  function preparar(){
   const reporte=node?.querySelector<HTMLElement>('.reporte-imprimible')
   if(!reporte||document.querySelector('[data-reporte-impresion]'))return
   // Print a normal document node; modal dialogs belong to the browser top layer.
   copia=reporte.cloneNode(true) as HTMLElement
   copia.dataset.reporteImpresion='true'
   copia.removeAttribute('id')
   copia.querySelectorAll('[id]').forEach(elemento=>elemento.removeAttribute('id'))
   document.body.appendChild(copia)
  }
  window.addEventListener('beforeprint',preparar)
  window.addEventListener('afterprint',limpiar)
  return()=>{window.clearTimeout(timer);observador.disconnect();window.removeEventListener('beforeprint',preparar);window.removeEventListener('afterprint',limpiar);limpiar();node?.close()}
 },[])
 return <dialog ref={ref} className={`modal-operacion documento-operacion ${clase} ${cerrando?'modal-saliendo':''}`} onCancel={e=>{e.preventDefault();cerrarAnimado()}} aria-labelledby={tituloId} aria-busy={cerrando} inert={cerrando}><header className="modal-operacion-header"><h2 id={tituloId}>{titulo}</h2><button type="button" onClick={cerrarAnimado} disabled={cerrando} aria-label="Cerrar ventana">Cerrar ✕</button></header>{(tieneReporte||correoReportePdf)&&<div className="correo-documento-acciones">{correoReportePdf&&<AccionesReporte ruta={correoReportePdf} titulo={titulo} correo={false}/>}<EnviarCorreo destinatarioInicial={correoDestinatario} reportePdfRuta={correoReportePdf} pacienteId={correoPacienteId} codigoCliente={correoClienteCodigo} titulo={titulo} reporte={()=>ref.current?.querySelector<HTMLElement>('.reporte-imprimible')??null}/></div>}{children}</dialog>
}
