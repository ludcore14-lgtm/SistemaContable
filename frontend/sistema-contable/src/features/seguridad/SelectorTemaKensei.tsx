import { useEffect, useState } from 'react'
import { aplicarTemaKensei, leerTemaKensei, type TemaKensei } from './temaKensei'

const opciones: { id: TemaKensei; nombre: string }[] = [
  { id: 'azul', nombre: 'Azul Kensei' },
  { id: 'rojo', nombre: 'Rojo y negro' },
  { id: 'dorado', nombre: 'Dorado y plateado' },
  { id: 'guatemala', nombre: 'Guatemala' },
]

export default function SelectorTemaKensei({ compacto = false }: { compacto?: boolean }) {
  const [tema, setTema] = useState<TemaKensei>(leerTemaKensei)
  useEffect(() => {
    const actualizar = () => setTema(leerTemaKensei())
    window.addEventListener('kensei-tema-cambio', actualizar)
    return () => window.removeEventListener('kensei-tema-cambio', actualizar)
  }, [])
  return <label className={`kensei-tema-selector${compacto ? ' compacto' : ''}`}>
    <span>Tema visual</span>
    <select aria-label="Tema visual de Kensei" value={tema} onChange={e => { const seleccionado = e.target.value as TemaKensei; setTema(seleccionado); aplicarTemaKensei(seleccionado) }}>
      {opciones.map(opcion => <option key={opcion.id} value={opcion.id}>{opcion.nombre}</option>)}
    </select>
  </label>
}

