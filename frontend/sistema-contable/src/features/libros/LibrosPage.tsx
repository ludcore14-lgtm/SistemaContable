import AccionesReporte from '../../components/AccionesReporte'
import LogoReporte from '../../components/LogoReporte'
import '../../components/documentosOperacion.css'
import BalanceComprobacion from './BalanceComprobacion'
import EstadosFinancieros from './EstadosFinancieros'
import { useEffect, useState } from 'react'
import { empresasApi } from '../../api/empresas'
import type { Empresa } from '../../api/empresas'
import { asientosApi } from '../../api/asientos'
import type { Asiento } from '../../api/asientos'
import { cuentasApi } from '../../api/cuentas'
import type { Cuenta } from '../cuentas/types'
import { request } from '../../api/client'
import type { Periodo } from '../asientos/crear'
import { importe } from '../asientos/importes'
import { diario, mayor, validarFechas } from './calculos'
import './libros.css'

const fecha = (value: string) => value.split('-').reverse().join('/')
const saldoTexto = (saldo: bigint) => `${importe(saldo < 0n ? -saldo : saldo)}${saldo > 0n ? ' Deudor' : saldo < 0n ? ' Acreedor' : ''}`

export default function LibrosPage() {
  const [empresas, setEmpresas] = useState<Empresa[]>([])
  const [empresaId, setEmpresaId] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [intento, setIntento] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    empresasApi.listar(controller.signal).then(data => {
      if (!controller.signal.aborted) { setEmpresas(data); setEmpresaId(data[0]?.id ?? '') }
    }).catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [intento])
  const empresa = empresas.find(e => e.id === empresaId)
  return <main className="app-shell documento-operacion libros-page">
    <header className="topbar"><div><p className="eyebrow">Contabilidad / Libros</p><h1>Libros contables</h1><p className="subtitle">Diario, Mayor y Balance de comprobación a partir de los asientos registrados.</p></div></header>
    <p className="message libros-aviso">Vista preliminar para revisión. La emisión de libros con folios habilitados y autorizados se incorporará en la siguiente etapa.</p>
    {loading ? <p role="status">Cargando empresas…</p> : error ? <p role="alert" className="message error">{error} <button onClick={() => { setError(''); setLoading(true); setIntento(i => i + 1) }}>Reintentar</button></p>
      : !empresas.length ? <p className="empty-state">Registra una empresa para consultar sus libros.</p>
      : <><label className="company-select">Empresa<select value={empresaId} onChange={e => setEmpresaId(e.target.value)}>{empresas.map(e => <option key={e.id} value={e.id}>{e.nombre}{e.activa ? '' : ' (inactiva)'}</option>)}</select></label>
        {empresa && <ConsultaLibros key={empresa.id} empresa={empresa} />}</>}
  </main>
}

function ConsultaLibros({ empresa }: { empresa: Empresa }) {
  const [datos, setDatos] = useState<{ asientos: Asiento[]; cuentas: Cuenta[]; periodos: Periodo[] } | null>(null)
  const [error, setError] = useState('')
  const [intento, setIntento] = useState(0)
  const [loading, setLoading] = useState(true)
  const [libro, setLibro] = useState('diario')
  const [periodoId, setPeriodoId] = useState('')
  const [desde, setDesde] = useState('')
  const [hasta, setHasta] = useState('')
  const [cuentaId, setCuentaId] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    Promise.all([asientosApi.listar(empresa.id, controller.signal), cuentasApi.listar(empresa.id, controller.signal),
      request<Periodo[]>(`/api/empresas/${encodeURIComponent(empresa.id)}/periodos-contables`, { signal: controller.signal })])
      .then(([asientos, cuentas, periodos]) => {
        if (controller.signal.aborted) return
        setDatos({ asientos, cuentas, periodos: [...periodos].sort((a, b) => b.fechaInicio.localeCompare(a.fechaInicio)) })
      }).catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [empresa.id, intento])
  const refresh = () => { setLoading(true); setError(''); setIntento(i => i + 1) }
  if (loading) return <p role="status">Cargando movimientos y cuentas…</p>
  if (error || !datos) return <p role="alert" className="message error">{error || 'No se pudieron cargar los libros.'} <button onClick={refresh}>Reintentar</button></p>
  const filtro = { empresaId: empresa.id, desde, hasta }
  const errorFechas = validarFechas(desde, hasta)
  const d = errorFechas ? null : diario(datos.asientos, filtro)
  const cuentas = [...datos.cuentas].sort((a, b) => a.codigo.localeCompare(b.codigo, 'es', { numeric: true }))
  const cuenta = cuentas.find(c => c.id === cuentaId)
  const m = d && cuenta ? mayor(datos.asientos, filtro, cuentaId) : null
  const nombreCuenta = (id: string) => { const c = cuentas.find(item => item.id === id); return c ? `${c.codigo} — ${c.nombre}` : `Cuenta no disponible (${id})` }
  const seleccionarPeriodo = (id: string) => {
    setPeriodoId(id)
    const p = datos.periodos.find(item => item.id === id)
    if (p) { setDesde(p.fechaInicio); setHasta(p.fechaFin) }
  }
  return <section className="empresa-list" aria-label="Consulta de libros">
    <div className="list-heading"><div><h2>{empresa.nombre}</h2><p className="form-help">NIT: {empresa.nit || 'Sin registrar'} · Moneda: quetzales (Q)</p></div><div><button onClick={refresh}>Actualizar</button><AccionesReporte disabled={!!errorFechas||(libro==='mayor'&&!m)} titulo="Libro contable" ruta={`/api/empresas/${empresa.id}/reportes/${({diario:'LibroDiario',mayor:'LibroMayor',balance:'BalanceComprobacion',general:'BalanceGeneral',resultados:'EstadoResultados'} as Record<string,string>)[libro]}?${new URLSearchParams({desde,hasta,...(cuentaId?{cuentaId}:{})})}`}/></div></div>
    <div className="libros-filtros">
      <label>Libro<select value={libro} onChange={e => setLibro(e.target.value)}><option value="diario">Libro Diario</option><option value="mayor">Libro Mayor</option><option value="balance">Balance de comprobación</option><option value="general">Balance general</option><option value="resultados">Estado de resultados</option></select></label>
      <label>Período<select value={periodoId} onChange={e => seleccionarPeriodo(e.target.value)}><option value="">Rango personalizado</option>{datos.periodos.map(p => <option key={p.id} value={p.id}>{String(p.mes).padStart(2, '0')}/{p.anio}{p.cerrado ? ' (cerrado)' : ' (abierto)'}</option>)}</select></label>
      <label>Desde<input type="date" value={desde} onChange={e => { setDesde(e.target.value); setPeriodoId('') }} /></label>
      <label>Hasta<input type="date" value={hasta} onChange={e => { setHasta(e.target.value); setPeriodoId('') }} /></label>
      {libro === 'mayor' && <label className="libro-cuenta">Cuenta<select value={cuentaId} onChange={e => setCuentaId(e.target.value)}><option value="">Selecciona una cuenta</option>{cuentas.map(c => <option key={c.id} value={c.id}>{c.codigo} — {c.nombre}{c.activa ? '' : ' (inactiva)'}</option>)}</select></label>}
    </div>
    <div className="reporte-imprimible"><LogoReporte/><header className="encabezado-impresion"><h2>{empresa.nombre}</h2><p>NIT: {empresa.nit || 'Sin registrar'} · Moneda GTQ</p></header>
    {errorFechas ? <p role="status" className="empty-state">{errorFechas}</p> : d && <>
      <p className="form-help libros-contexto">Del {fecha(desde)} al {fecha(hasta)} · {d.asientos} asientos vigentes. {d.anulados} anulados en el rango, excluidos de importes y saldos; se conservan en Asientos para auditoría.</p>
      {libro === 'general' || libro === 'resultados' ? <EstadosFinancieros asientos={datos.asientos} cuentas={cuentas} filtro={filtro} tipo={libro} /> : libro === 'balance' ? <BalanceComprobacion asientos={datos.asientos} cuentas={cuentas} filtro={filtro} /> : libro === 'diario' ? <>
        <h3>Libro Diario</h3>
        {!d.lineas.length ? <p className="empty-state">No hay asientos vigentes en este rango.</p> : <div className="table-wrap" role="region" aria-label="Movimientos del Diario" tabIndex={0}><table>
          <caption className="sr-only">Libro Diario de {empresa.nombre}, importes en quetzales</caption>
          <thead><tr><th>Fecha / Asiento</th><th>Concepto / Referencia</th><th>Cuenta</th><th>Descripción</th><th className="money">Debe</th><th className="money">Haber</th></tr></thead>
          <tbody>{d.lineas.map(l => <tr key={l.id}><td className="nowrap">{fecha(l.fecha)}<strong>#{l.numero} · Línea {l.linea}</strong></td><td>{l.concepto}{l.referencia && <small className="libro-referencia">{l.referencia}</small>}</td><td>{nombreCuenta(l.cuentaId)}</td><td>{l.descripcion || '—'}</td><td className="money">{importe(l.debe)}</td><td className="money">{importe(l.haber)}</td></tr>)}</tbody>
          <tfoot><tr><th colSpan={4}>Totales (Q)</th><td className="money">{importe(d.debe)}</td><td className="money">{importe(d.haber)}</td></tr></tfoot>
        </table></div>}
        <p className={`asiento-balance ${d.debe !== d.haber ? 'unbalanced' : ''}`} role="status">{d.debe === d.haber ? 'Totales cuadrados' : `Diferencia: Q${importe(d.debe - d.haber)}`}</p>
      </> : !m ? <p className="empty-state">Selecciona una cuenta para consultar su Mayor.</p> : <>
        <h3>Libro Mayor · {nombreCuenta(cuentaId)}</h3>
        <p className="form-help">Saldo inicial calculado con los asientos vigentes anteriores al {fecha(desde)}. Incluye únicamente movimientos de esta cuenta, sin consolidar subcuentas. Para una apertura completa deben estar registrados los saldos de apertura.</p>
        <div className="libro-saldos" role="status"><span>Saldo inicial: <strong>Q{saldoTexto(m.inicial)}</strong></span><span>Saldo final: <strong>Q{saldoTexto(m.final)}</strong></span></div>
        {!m.lineas.length ? <p className="empty-state">Sin movimientos en el rango. Se conserva el saldo inicial.</p> : <div className="table-wrap" role="region" aria-label="Movimientos del Mayor" tabIndex={0}><table>
          <caption className="sr-only">Libro Mayor, importes en quetzales y saldos deudores o acreedores</caption>
          <thead><tr><th>Fecha / Asiento</th><th>Concepto / Referencia</th><th>Descripción</th><th className="money">Debe</th><th className="money">Haber</th><th className="money">Saldo</th></tr></thead>
          <tbody>{m.lineas.map(l => <tr key={l.id}><td className="nowrap">{fecha(l.fecha)}<strong>#{l.numero} · Línea {l.linea}</strong></td><td>{l.concepto}{l.referencia && <small className="libro-referencia">{l.referencia}</small>}</td><td>{l.descripcion || '—'}</td><td className="money">{importe(l.debe)}</td><td className="money">{importe(l.haber)}</td><td className="money">{saldoTexto(l.saldo)}</td></tr>)}</tbody>
          <tfoot><tr><th colSpan={3}>Movimientos y saldo final (Q)</th><td className="money">{importe(m.debe)}</td><td className="money">{importe(m.haber)}</td><td className="money">{saldoTexto(m.final)}</td></tr></tfoot>
        </table></div>}
      </>}
    </>}
    </div>
  </section>
}
