import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { hora12 } from '../../utils/horas'
import { espacios, inicioSemana, sumarDias, minutos, type Ocupacion } from './horarios'
import './consultas-mejoras.css'

export default function CalendarioCitas({ base, fecha, profesional, excluirId, hora, fin, elegir }: { base: string; fecha: string; profesional: string; excluirId?: string; hora: string; fin: string; elegir: (fecha: string, hora: string, fin: string) => void }) {
 const [semana, setSemana] = useState(() => inicioSemana(fecha)); const [desde, setDesde] = useState('08:00'); const [hasta, setHasta] = useState('18:00'); const [duracion, setDuracion] = useState(() => { const d = minutos(fin) - minutos(hora); return [15,30,45,60,90,120].includes(d) ? d : 30 })
 const [datos, setDatos] = useState<{ clave: string; citas: Ocupacion[] } | null>(null); const [error, setError] = useState(''); const [revision, setRevision] = useState(0)
 const clave = JSON.stringify([semana, profesional.trim(), excluirId])
 useEffect(() => { if (fecha) setSemana(inicioSemana(fecha)) }, [fecha])
 useEffect(() => {
  setError(''); if (!profesional.trim()) return
  const c = new AbortController(); const timer = setTimeout(() => {
   const query = new URLSearchParams({ desde: semana, hasta: sumarDias(semana, 6), profesional: profesional.trim(), ...(excluirId ? { excluirId } : {}) })
   void request<Ocupacion[]>(base + '/horarios?' + query, { signal: c.signal }).then(citas => { if (!c.signal.aborted) setDatos({ clave, citas }) }).catch(e => { if (!c.signal.aborted) setError((e as Error).message) })
  }, 250)
  return () => { c.abort(); clearTimeout(timer) }
 }, [base, semana, profesional, excluirId, clave, revision])
 const listo = !!profesional.trim() && !error && datos?.clave === clave
 const dias = Array.from({ length: 7 }, (_, i) => sumarDias(semana, i))
 return <section className="calendario-citas" aria-label="Calendario para seleccionar horario"><h3>Elige un espacio disponible</h3><p>Los espacios corresponden al profesional indicado. Puedes ajustar el horario que deseas visualizar; al guardar se vuelve a comprobar la disponibilidad.</p>
  <div className="calendario-citas-filtros"><label>Mostrar desde<input type="time" value={desde} onChange={e => setDesde(e.target.value)}/></label><label>Mostrar hasta<input type="time" value={hasta} onChange={e => setHasta(e.target.value)}/></label><label>Duración<select value={duracion} onChange={e => setDuracion(Number(e.target.value))}>{[15,30,45,60,90,120].map(n => <option value={n} key={n}>{n} minutos</option>)}</select></label><button type="button" onClick={() => setRevision(v => v + 1)}>Actualizar agenda</button></div>
  <div className="calendario-citas-navegacion"><button type="button" onClick={() => setSemana(sumarDias(semana, -7))}>← Semana anterior</button><strong>{semana} al {sumarDias(semana, 6)}</strong><button type="button" onClick={() => setSemana(sumarDias(semana, 7))}>Semana siguiente →</button></div>
  {!profesional.trim() ? <p>Indica el profesional para mostrar su calendario.</p> : error ? <p role="alert">{error}</p> : !listo ? <p role="status">Consultando citas programadas…</p> : null}
  {listo && <div className="calendario-citas-semana">{dias.map(dia => {
   const citas = datos.citas.filter(c => c.fecha === dia); const huecos = espacios(dia, desde, hasta, duracion, citas)
   return <section key={dia} className={dia === fecha ? 'dia-elegido' : ''}><h4>{new Intl.DateTimeFormat('es-GT', { weekday: 'short', day: '2-digit', month: 'short', timeZone: 'UTC' }).format(new Date(dia + 'T12:00:00Z'))}</h4><p className="calendario-resumen">{citas.length} cita{citas.length === 1 ? '' : 's'} programada{citas.length === 1 ? '' : 's'}</p><div className="calendario-citas-ocupadas">{citas.map(c => <p key={c.id}>{hora12(c.hora)}–{hora12(c.fin)} · Ocupado</p>)}</div><div className="calendario-citas-espacios">{huecos.map(h => <button type="button" key={h.hora} disabled={h.ocupado} aria-pressed={dia === fecha && h.hora === hora} onClick={() => elegir(dia, h.hora, h.fin)}><strong>{hora12(h.hora)}</strong><small>{h.ocupado ? 'Ocupado' : dia === fecha && h.hora === hora ? 'Seleccionado' : 'Disponible'}</small></button>)}{!huecos.length && <p>Ajusta el rango de horas o la duración.</p>}</div></section>
  })}</div>}
 </section>
}
