import '../../components/documentosOperacion.css'
import { useEffect, useState } from 'react'
import { empresasApi } from '../../api/empresas'
import type { Empresa } from '../../api/empresas'
import { CuentaWorkspace } from './CuentaWorkspace'

export default function CuentasPage() {
  const [empresas, setEmpresas] = useState<Empresa[]>([])
  const [empresaId, setEmpresaId] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    empresasApi.listar(controller.signal).then(data => {
      setEmpresas(data)
      setEmpresaId(data[0]?.id ?? '')
    }).catch((e: Error) => { if (!controller.signal.aborted) setError(e.message) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [attempt])
  return <main className="app-shell documento-operacion">
    <header className="topbar"><div><p className="eyebrow">Contabilidad / Catálogos</p><h1>Plan de cuentas</h1><p className="subtitle">Organiza las cuentas y subcuentas de cada empresa.</p></div></header>
    {error ? <div role="alert" className="message error">{error} <button onClick={() => { setError(''); setLoading(true); setAttempt(attempt + 1) }}>Reintentar</button></div>
      : loading ? <p role="status">Cargando empresas…</p>
      : empresas.length === 0 ? <p className="empty-state">Registra una empresa en la sección Empresas para comenzar.</p>
      : <><label className="company-select">Empresa<select value={empresaId} onChange={e => setEmpresaId(e.target.value)}>{empresas.map(empresa => <option key={empresa.id} value={empresa.id}>{empresa.nombre}</option>)}</select></label>
        <CuentaWorkspace key={empresaId} empresaId={empresaId} /></>}
  </main>
}
