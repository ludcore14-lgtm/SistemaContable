import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { hora12 } from '../../utils/horas'
import ModalOperacion from '../../components/ModalOperacion'
type Cambio = { id: string; fechaAnterior: string; horaAnterior: string; finAnterior: string; profesionalAnterior: string; fechaNueva: string; horaNueva: string; finNueva: string; profesionalNuevo: string; motivo: string; usuario: string; createdAtUtc: string }
export default function ReprogramacionesCita({ base, citaId, cerrar }: { base: string; citaId: string; cerrar: () => void }) {
 const [datos, setDatos] = useState<Cambio[] | null>(null); const [error, setError] = useState('')
 useEffect(() => { const c = new AbortController(); void request<Cambio[]>(`${base}/citas/${citaId}/reprogramaciones`, { signal: c.signal }).then(setDatos).catch(e => { if (!c.signal.aborted) setError((e as Error).message) }); return () => c.abort() }, [base, citaId])
 return <ModalOperacion titulo="Historial de reprogramaciones" cerrar={cerrar}>{error && <p role="alert">{error}</p>}{!datos && !error && <p>Cargando historial…</p>}{datos && !datos.length && <p>Esta cita no tiene reprogramaciones registradas.</p>}{datos?.map(c => <article className="reprogramacion-historial" key={c.id}><p><strong>Anterior:</strong> {c.fechaAnterior} · {hora12(c.horaAnterior)}–{hora12(c.finAnterior)} · {c.profesionalAnterior}</p><p><strong>Nuevo:</strong> {c.fechaNueva} · {hora12(c.horaNueva)}–{hora12(c.finNueva)} · {c.profesionalNuevo}</p><p><strong>Motivo:</strong> {c.motivo}</p><small>{c.usuario} · {new Intl.DateTimeFormat('es-GT', { dateStyle: 'short', timeStyle: 'short', timeZone: 'America/Guatemala' }).format(new Date(c.createdAtUtc))}</small></article>)}</ModalOperacion>
}
