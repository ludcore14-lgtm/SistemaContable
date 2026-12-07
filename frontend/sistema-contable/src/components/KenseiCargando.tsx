import emblema from '../assets/kensei-symbol.png'
import './kenseiCargando.css'

export default function KenseiCargando({ visible }: { visible: boolean }) {
  if (!visible) return null
  return <div className="kensei-cargando" role="status" aria-live="polite" aria-label="Kensei está trabajando">
    <div className="kensei-cargando-tarjeta"><span className="kensei-cargando-logo"><img src={emblema} alt=""/></span><strong>Kensei está trabajando</strong><span>Un momento, por favor…</span><span className="kensei-cargando-puntos" aria-hidden="true"><i/><i/><i/></span></div>
  </div>
}
