import {hora24} from '../utils/horas'
export default function Hora12({valor,cambiar,titulo,requerido=false}:{valor:string;cambiar:(valor:string)=>void;titulo:string;requerido?:boolean}){
 const valido=/^\d{2}:\d{2}/.test(valor),[h,m]=(valido?valor:'09:00').split(':').map(Number),periodo=h<12?'AM':'PM'
 return <div style={{display:'grid',gridTemplateColumns:'1fr 1fr 1fr',gap:6}}>
 <select aria-label={titulo+' · hora'} required={requerido} value={valido?String(h%12||12):''} onChange={e=>cambiar(hora24(Number(e.target.value),m,periodo))}><option value="" disabled>Hora</option>{Array.from({length:12},(_,i)=><option key={i} value={i+1}>{i+1}</option>)}</select>
 <select aria-label={titulo+' · minutos'} value={m} onChange={e=>cambiar(hora24(h%12||12,Number(e.target.value),periodo))}>{Array.from({length:60},(_,i)=><option key={i} value={i}>{String(i).padStart(2,'0')}</option>)}</select>
 <select aria-label={titulo+' · AM o PM'} value={periodo} onChange={e=>cambiar(hora24(h%12||12,m,e.target.value))}><option>AM</option><option>PM</option></select></div>
}
