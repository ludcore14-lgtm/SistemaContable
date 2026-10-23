import { useEffect, useRef, useState } from 'react'
import { request } from '../api/client'
import { parseCompra } from '../features/compras/importesCompra'

type Props = { empresaId: string | undefined; fecha: string; tasa: string; ruta?: string; disabled?: boolean; onChange: (tasa: string) => void }

// Una consulta tardía nunca reemplaza una tasa editada ni un documento en revisión.
export default function ReferenciaBanguat(props: Props) {
  const { empresaId, fecha, ruta = 'inventario-tipo-cambio' } = props
  const [estado, setEstado] = useState({ consultando: true, mensaje: '' })
  const [intento, setIntento] = useState(0)
  const actual = useRef(props)
  useEffect(() => { actual.current = props }, [props])
  useEffect(() => {
    const abort = new AbortController()
    const tasaInicial = actual.current.tasa
    Promise.resolve().then(async () => {
      if (abort.signal.aborted) return
      setEstado({ consultando: true, mensaje: '' })
      try {
        if (!empresaId) throw new Error('Selecciona una empresa antes de consultar el tipo de cambio.')
        const d = await request<{ fecha: string; tipoCambio: string }>(`/api/empresas/${empresaId}/${ruta}`, { signal: abort.signal }, parseCompra)
        if (abort.signal.aborted) return
        const p = actual.current
        if (d.fecha !== fecha) {
          setEstado({ consultando: false, mensaje: `Banguat devolvió la referencia del ${d.fecha}. Para el documento del ${fecha || 'día seleccionado'}, ingresa la tasa documentada de esa fecha.` })
          return
        }
        const aplicar = !p.disabled && !p.tasa && p.tasa === tasaInicial
        if (aplicar) p.onChange(d.tipoCambio)
        setEstado({ consultando: false, mensaje: `Banco de Guatemala · ${d.fecha} · GTQ ${d.tipoCambio} por USD. ${aplicar ? 'Puedes reemplazarla por la tasa documentada.' : 'Se conservó la tasa ingresada.'}` })
      } catch (e) {
        if (!abort.signal.aborted) setEstado({ consultando: false, mensaje: (e instanceof Error ? e.message : 'No se pudo consultar Banguat.') + ' Ingresa la tasa documentada o vuelve a consultar.' })
      }
    })
    return () => abort.abort()
  }, [empresaId, fecha, ruta, intento])
  return <div><button type="button" disabled={props.disabled || estado.consultando || !fecha} onClick={() => setIntento(i => i + 1)}>{estado.consultando ? 'Consultando Banguat…' : 'Consultar referencia de Banguat'}</button><p role="status">{estado.mensaje}</p></div>
}
