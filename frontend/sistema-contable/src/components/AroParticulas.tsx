import {useEffect,useRef} from 'react'

export default function AroParticulas(){
 const canvas=useRef<HTMLCanvasElement>(null)
 useEffect(()=>{
  const nodo=canvas.current;if(!nodo)return
  const ctx=nodo.getContext('2d');if(!ctx)return
  let tamano=260
  let semilla=731;const azar=()=>{semilla=(semilla*16807)%2147483647;return semilla/2147483647}
  const puntos=Array.from({length:1100},()=>({angulo:azar()*Math.PI*2,banda:(azar()+azar()+azar()-1.5)*.045,radio:.35+azar()*1.1,brillo:.15+azar()*.65}))
  const ajustar=()=>{tamano=nodo.clientWidth||260;const dpr=Math.min(window.devicePixelRatio||1,2.5);nodo.width=Math.round(tamano*dpr);nodo.height=Math.round(tamano*dpr);ctx.setTransform(dpr,0,0,dpr,0,0);dibujar()}
  const observer=new ResizeObserver(ajustar);observer.observe(nodo);ajustar()
  function dibujar(){
   if(!ctx)return
   ctx.clearRect(0,0,tamano,tamano);ctx.globalCompositeOperation='lighter'
   const centro=tamano/2
   // Soft wisps, with no solid circle or comet heads.
   for(let i=0;i<84;i++){
    const a=i*Math.PI*2/84;const r=tamano*(.39+Math.sin(a*5)*.012)
    const x=centro+Math.cos(a)*r,y=centro+Math.sin(a)*r,halo=tamano*.047
    const g=ctx.createRadialGradient(x,y,0,x,y,halo);g.addColorStop(0,`rgba(39,83,255,${.09+Math.sin(a*7)*.025})`);g.addColorStop(.4,'rgba(38,74,245,.04)');g.addColorStop(1,'rgba(28,55,240,0)');ctx.fillStyle=g;ctx.fillRect(x-halo,y-halo,halo*2,halo*2)
   }
   for(const p of puntos){
    const a=p.angulo,r=tamano*(.39+p.banda)
    const x=centro+Math.cos(a)*r,y=centro+Math.sin(a)*r,alpha=p.brillo
    ctx.beginPath();ctx.arc(x,y,p.radio*tamano/260,0,Math.PI*2);ctx.fillStyle=`rgba(${80+Math.round(alpha*75)},${120+Math.round(alpha*65)},255,${alpha})`;ctx.fill()
   }
  }
  dibujar();
  return()=>{observer.disconnect()}
 },[])
 return <canvas ref={canvas} className="kensei-aro-particulas" aria-hidden="true"/>
}
