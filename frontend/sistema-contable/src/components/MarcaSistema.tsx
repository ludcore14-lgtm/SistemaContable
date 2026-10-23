import AroParticulas from './AroParticulas'
import nombreMarca from '../assets/kensei-wordmark.svg'
import simbolo from '../assets/kensei-symbol.png'
export default function MarcaSistema({compacta=false}:{compacta?:boolean}){return <div className={compacta?'marca-nexora compacta':'marca-nexora'}><div className="marca-simbolo">{!compacta&&<AroParticulas/>}<img src={simbolo} alt="Logo KENSEI ERP"/>{!compacta&&<><i className="destello-nexora" aria-hidden="true"/><i className="destello-nexora segundo" aria-hidden="true"/></>}</div><div>{compacta?<strong>KENSEI <em>ERP</em></strong>:<><img className="marca-nombre" src={nombreMarca} alt="KENSEI"/><span className="kensei-erp">| ERP</span></>}<small>Gestiona · Integra · Impulsa</small></div></div>}
