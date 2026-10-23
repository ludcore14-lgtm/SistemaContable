import AdministrarReportes from './AdministrarReportes'
import {obtenerSesion} from '../../api/sesion'

export default function AdministrarReportesPage(){
 const sesion=obtenerSesion()
 if(!sesion?.esSuperUsuario)return <main className="app-shell"><p>No tienes permisos para administrar reportes.</p></main>
 if(!sesion.empresaId)return <main className="app-shell"><h1>Administrar reportes</h1><p>Selecciona una empresa para administrar sus reportes.</p></main>
 return <main className="app-shell documento-operacion"><header className="topbar"><div><p className="eyebrow">Administración</p><h1>Configuración de reportes</h1></div></header><AdministrarReportes key={sesion.empresaId} empresaId={sesion.empresaId} modulo="Consultas" guardado={()=>{}}/></main>
}
