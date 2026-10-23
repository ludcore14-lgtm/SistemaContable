import {useEffect,useRef} from 'react'

export default function AroParticulas(){
 const canvas=useRef<HTMLCanvasElement>(null)
 useEffect(()=>{
  const nodo=canvas.current;if(!nodo)return
  const ctx=nodo.getContext('2d');if(!ctx)return
  const movimiento=window.matchMedia('(prefers-reduced-motion: reduce)')
  let frame=0,anterior=0,tamano=260
  let semilla=731;const azar=()=>{semilla=(semilla*16807)%2147483647;return semilla/2147483647}
  const puntos=Array.from({length:1000},()=>({angulo:azar()*Math.PI*2,banda:(azar()+azar()+azar()-1.5)*.045,fase:azar()*Math.PI*2,radio:.35+azar()*1.1,brillo:.15+azar()*.65,velocidad:.035+azar()*.045}))
  const ajustar=()=>{tamano=nodo.clientWidth||260;const dpr=Math.min(window.devicePixelRatio||1,2);nodo.width=Math.round(tamano*dpr);nodo.height=Math.round(tamano*dpr);ctx.setTransform(dpr,0,0,dpr,0,0)}
  const observer=new ResizeObserver(ajustar);observer.observe(nodo);ajustar()
  function dibujar(ms:number){
   if(!ctx)return
   const tiempo=movimiento.matches?0:ms/1000
   ctx.clearRect(0,0,tamano,tamano);ctx.globalCompositeOperation='lighter'
   const centro=tamano/2
   // Soft wisps, with no solid circle or comet heads.
   for(let i=0;i<70;i++){
    const a=i*Math.PI*2/70+tiempo*.045;const r=tamano*(.39+Math.sin(a*5+tiempo*.7)*.012)
    const x=centro+Math.cos(a)*r,y=centro+Math.sin(a)*r,halo=tamano*.047
    const g=ctx.createRadialGradient(x,y,0,x,y,halo);g.addColorStop(0,`rgba(39,83,255,${.08+Math.sin(a*7+tiempo)*.025})`);g.addColorStop(.4,'rgba(38,74,245,.035)');g.addColorStop(1,'rgba(28,55,240,0)');ctx.fillStyle=g;ctx.fillRect(x-halo,y-halo,halo*2,halo*2)
   }
   for(const p of puntos){
    const a=p.angulo+tiempo*p.velocidad,r=tamano*(.39+p.banda+Math.sin(p.fase+tiempo*.65)*.008)
    const x=centro+Math.cos(a)*r,y=centro+Math.sin(a)*r,alpha=p.brillo*(.45+.55*(Math.sin(p.fase+tiempo*1.4)+1)/2)
    ctx.beginPath();ctx.arc(x,y,p.radio*tamano/260,0,Math.PI*2);ctx.fillStyle=`rgba(${80+Math.round(alpha*75)},${120+Math.round(alpha*65)},255,${alpha})`;ctx.fill()
   }
  }
  function animar(ms:number){if(!document.hidden&&ms-anterior>=33){dibujar(ms);anterior=ms}frame=requestAnimationFrame(animar)}
  const iniciar=()=>{cancelAnimationFrame(frame);if(movimiento.matches)dibujar(0);else frame=requestAnimationFrame(animar)}
  iniciar();movimiento.addEventListener('change',iniciar)
  return()=>{cancelAnimationFrame(frame);observer.disconnect();movimiento.removeEventListener('change',iniciar)}
 },[])
 return <canvas ref={canvas} className="kensei-aro-particulas" aria-hidden="true"/>
}
