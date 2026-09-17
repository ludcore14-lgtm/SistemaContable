import { useState } from 'react'
import EmpresasPage from './features/empresas/EmpresasPage'
import CuentasPage from './features/cuentas/CuentasPage'
import AsientosPage from './features/asientos/AsientosPage'
import './App.css'

export default function App() {
  const [page, setPage] = useState<'cuentas' | 'empresas' | 'asientos'>('cuentas')
  return <>
    <nav className="main-nav" aria-label="Navegación principal">
      <strong>SistemaContable</strong>
      <button aria-current={page === 'cuentas' ? 'page' : undefined} onClick={() => setPage('cuentas')}>Plan de cuentas</button>
      <button aria-current={page === 'empresas' ? 'page' : undefined} onClick={() => setPage('empresas')}>Empresas</button>
      <button aria-current={page === 'asientos' ? 'page' : undefined} onClick={() => setPage('asientos')}>Asientos</button>
    </nav>
    {page === 'empresas' ? <EmpresasPage /> : page === 'asientos' ? <AsientosPage /> : <CuentasPage />}
  </>
}
