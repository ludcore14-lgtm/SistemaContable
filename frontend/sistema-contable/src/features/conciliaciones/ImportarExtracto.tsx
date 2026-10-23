import { sinCerosDecimales } from '../../utils/numeros'
import { useState } from 'react'
import { leerCsv, validarFila, claveMovimiento } from './importacion'
import type { FilaImportada } from './importacion'

type Props = { desde: string; hasta: string; existentes: FilaImportada[]; disabled: boolean; agregar: (filas: FilaImportada[]) => void }
export default function ImportarExtracto({ desde, hasta, existentes, disabled, agregar }: Props) {
  const [hojas, setHojas] = useState<{ nombre: string; filas: string[][] }[]>([]), [hoja, setHoja] = useState(0)
  const [columnas, setColumnas] = useState([0, 1, 2, 3]), [error, setError] = useState(''), [leyendo, setLeyendo] = useState(false)
  const [revision, setRevision] = useState<{ fila: number; datos?: FilaImportada; error?: string; duplicado: boolean; incluir: boolean }[] | null>(null)
  async function cargar(file: File) {
    setHojas([]); setRevision(null); setError(''); setLeyendo(true)
    try {
      if (file.size > 5 * 1024 * 1024) throw new Error('Máximo 5 MB por archivo.')
      let resultado: { nombre: string; filas: string[][] }[]
      if (/\.csv$/i.test(file.name)) resultado = [{ nombre: file.name, filas: leerCsv(await file.text()) }]
      else if (/\.xlsx$/i.test(file.name)) {
        const { leerExcel } = await import('./leerExcel'); resultado = await leerExcel(await file.arrayBuffer())
      } else throw new Error('Seleccioná un archivo CSV o Excel XLSX.')
      if (!resultado.length || !resultado.some(h => h.filas.length > 1)) throw new Error('El archivo no contiene encabezados y movimientos.')
      setHojas(resultado); setHoja(0); setColumnas([0, 1, 2, 3])
    } catch (e) { setError((e as Error).message) } finally { setLeyendo(false) }
  }
  function revisar() {
    if (new Set(columnas).size !== 4) { setError('Elegí una columna distinta para cada campo.'); return }
    const vistos = new Set(existentes.map(claveMovimiento))
    setError('')
    setRevision(hojas[hoja].filas.slice(1).map((fila, i) => {
      try { const datos = validarFila(fila, columnas, desde, hasta); const clave = claveMovimiento(datos); const duplicado = vistos.has(clave); vistos.add(clave); return { fila: i + 2, datos, duplicado, incluir: !duplicado } }
      catch (e) { return { fila: i + 2, error: (e as Error).message, duplicado: false, incluir: false } }
    }))
  }
  async function plantillaExcel() {
    setLeyendo(true); setError('')
    try {
      const { crearPlantillaExcel } = await import('./plantillaExcel')
      const buffer = await crearPlantillaExcel()
      const url = URL.createObjectURL(new Blob([new Uint8Array(buffer)], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }))
      const a = document.createElement('a'); a.href = url; a.download = 'plantilla-extracto.xlsx'; a.click()
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
    } catch { setError('No se pudo generar la plantilla Excel. Intentá nuevamente.') }
    finally { setLeyendo(false) }
  }
  function plantilla() { const blob = new Blob(['\uFEFFfecha,referencia,concepto,importe\r\n'], { type: 'text/csv;charset=utf-8' }); const url = URL.createObjectURL(blob); const a = document.createElement('a'); a.href = url; a.download = 'plantilla-extracto.csv'; a.click(); URL.revokeObjectURL(url) }
  return <section><h2>Importar extracto de Excel o CSV</h2><p>Primera fila: encabezados. Entradas positivas y salidas negativas; importes sin separadores de miles. Elegí las fechas del corte antes de revisar. Los saldos del extracto se completan por separado.</p><fieldset disabled={disabled || leyendo}>
    <button type="button" onClick={plantilla}>Descargar plantilla CSV</button><button type="button" onClick={() => void plantillaExcel()}>Descargar plantilla Excel</button><label>Archivo<input type="file" accept=".csv,.xlsx" onChange={e => { const f = e.target.files?.[0]; if (f) void cargar(f); e.target.value = '' }} /></label>
    {leyendo && <p>Leyendo archivo…</p>}{error && <p role="alert">{error}</p>}
    {hojas.length > 0 && <><label>Hoja<select value={hoja} onChange={e => { setHoja(Number(e.target.value)); setRevision(null) }}>{hojas.map((h, i) => <option key={i} value={i}>{h.nombre}</option>)}</select></label>
    {['Fecha', 'Referencia', 'Concepto', 'Importe'].map((campo, i) => <label key={campo}>{campo}<select value={columnas[i]} onChange={e => { setColumnas(c => c.map((v, j) => j === i ? Number(e.target.value) : v)); setRevision(null) }}>{hojas[hoja].filas[0]?.map((nombre, n) => <option key={n} value={n}>{n + 1}: {nombre}</option>)}</select></label>)}<button type="button" onClick={revisar}>Revisar archivo</button></>}
    {revision && <><h3>Vista previa de importación</h3><p>Posibles duplicados sin seleccionar. Revisá cada fila antes de incorporarla. Agregar al borrador todavía requiere revisar y confirmar su guardado.</p><table><thead><tr><th>Incluir</th><th>Fila</th><th>Fecha</th><th>Referencia / concepto</th><th>Importe</th><th>Observación</th></tr></thead><tbody>{revision.map((r, i) => <tr key={r.fila}><td><input aria-label={`Incluir fila ${r.fila}`} type="checkbox" disabled={!!r.error} checked={r.incluir} onChange={e => setRevision(v => v!.map((f, j) => j === i ? { ...f, incluir: e.target.checked } : f))} /></td><td>{r.fila}</td><td>{r.datos?.fecha}</td><td>{r.datos?.referencia} · {r.datos?.concepto}</td><td>{sinCerosDecimales(r.datos?.importe)}</td><td>{r.error ?? (r.duplicado ? 'Posible duplicado' : 'Válida')}</td></tr>)}</tbody></table>
    <button type="button" disabled={!revision.some(r => r.incluir) || existentes.length + revision.filter(r => r.incluir).length > 1000} onClick={() => { const filas = revision.filter(r => r.incluir && r.datos).map(r => r.datos!); if (filas.some(f => f.fecha < desde || f.fecha > hasta)) { setError('Cambió el corte. Revisá el archivo nuevamente.'); return }; agregar(filas); setRevision(null); setHojas([]) }}>Agregar filas seleccionadas al borrador</button><button type="button" onClick={() => { setRevision(null); setHojas([]) }}>Cancelar importación</button></>}
  </fieldset></section>
}
