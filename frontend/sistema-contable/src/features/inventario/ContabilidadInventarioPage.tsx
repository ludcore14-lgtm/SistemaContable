import {nuevoId} from '../../utils/identificadores'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import { useEffect, useRef, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
import { parseValoracion, textoValor as n } from './importesValoracion'
type Estado = {
 activa: boolean; fecha: string; valorInventario: string; valorContable: string; diferencia: string;
 cuentas: { id: string; codigo: string; nombre: string; activa: boolean }[];
 ultimosDocumentos: { origen: string; documentoId: string; asientoId: string | null; importeContable: string; variacionValor: string; createdAtUtc: string }[]
}
const usos: Record<string,string> = { '1.1.4.1': 'Inventario (GTQ)', '2.3.1': 'Entradas normales GTQ: pendientes de factura', '2.3.2': 'Entradas normales USD: pendientes de factura', '5.1': 'Salidas normales: costo de ventas', '4.2': 'Ajustes y correcciones que aumentan el valor', '6.1': 'Ajustes y correcciones que reducen el valor', '3.1': 'Apertura temporal por conciliar' }
export default function ContabilidadInventarioPage() {
 const base = `/api/empresas/${obtenerSesion()?.empresaId}/inventario-contabilidad`
 const [datos,setDatos] = useState<Estado | null>(null)
 const [error,setError] = useState(''); const [version,setVersion] = useState(0)
 const [confirmado,setConfirmado] = useState(false); const [ocupado,setOcupado] = useState(false)
 const solicitud = useRef(nuevoId()); const enviando = useRef(false)
 useEffect(() => { const c=new AbortController(); request<Estado>(base,{signal:c.signal},parseValoracion<Estado>).then(d=>{if(!c.signal.aborted){setDatos(d);setError('')}}).catch(e=>{if(!c.signal.aborted)setError(e.message)});return()=>c.abort() },[base,version])
 async function activar() {
  if(!datos || !confirmado || enviando.current)return
  enviando.current=true;setOcupado(true);setError('')
  try { await request(base+'/activar',{method:'POST',body:JSON.stringify({solicitudId:solicitud.current,valorEsperado:datos.valorInventario})});setConfirmado(false);setVersion(v=>v+1) }
  catch(e){setError(e instanceof Error?e.message:'No se pudo activar.')}
  finally{enviando.current=false;setOcupado(false)}
 }
 return <main className="app-shell documento-operacion"><header className="topbar"><div><p className="eyebrow">Inventario y contabilidad</p><h1>Integración contable</h1></div><button disabled={ocupado} onClick={()=>{setConfirmado(false);setVersion(v=>v+1)}}>Actualizar</button></header>
 {error&&<p role="alert" className="message error">{error}</p>}
 {datos&&<section className="empresa-list"><h2>{datos.activa?'Integración activa':'Revisar apertura e integración'}</h2><p>Fecha de Guatemala: {datos.fecha}. Los asientos de inventario se generan en GTQ; el documento de origen conserva su costo y moneda original.</p>
 <p>Valor de inventario: <strong>GTQ {n(datos.valorInventario,8)}</strong>.</p>
 {datos.activa?<><p>Saldo de la cuenta de inventario: GTQ {n(datos.valorContable,2)}.</p><p>Diferencia al comparar valores redondeados a centavos: GTQ {n(datos.diferencia,2)}.</p><p>Los movimientos posteriores y sus asientos se guardan juntos. Los traslados no generan asientos.</p></>:<><p>La activación registrará un asiento de apertura con fecha {datos.fecha}: débito a inventario y crédito a saldos de apertura por conciliar por <strong>GTQ {n(datos.valorInventario,2)}</strong>.</p><p>La contrapartida de apertura es temporal y deberá conciliarse con los saldos iniciales de la empresa. Los movimientos anteriores quedan incluidos en esta apertura; no se contabilizan nuevamente uno a uno.</p></>}
 <div className="table-wrap"><table><thead><tr><th>Uso</th><th>Cuenta</th><th>Estado</th></tr></thead><tbody>{Object.entries(usos).map(([codigo,uso])=>{const c=datos.cuentas.find(x=>x.codigo===codigo);return <tr key={codigo}><td>{uso}</td><td>{codigo} · {c?.nombre??'No encontrada'}</td><td>{c?.activa?'Activa':'Revisar'}</td></tr>})}</tbody></table></div>
 <p className="form-help">Esta configuración usa cuentas por tipo de operación. Las entradas normales se registran como recepciones pendientes de factura; las salidas normales como costo de ventas. Los ajustes usan sus cuentas de diferencias. No se generan facturas, impuestos ni cuentas por pagar definitivas. Las tasas históricas no se reemplazan por la tasa del día.</p>
 {!datos.activa&&puede('inventario.contabilidad.administrar')&&<ModalFormulario titulo="Activar integración contable"><label className="checkbox"><input type="checkbox" disabled={ocupado} checked={confirmado} onChange={e=>setConfirmado(e.target.checked)}/>He revisado el valor inicial y las cuentas; confirmo el asiento de apertura y la contabilización automática de operaciones futuras.</label><button className="primary-button" disabled={!confirmado||ocupado} onClick={()=>void activar()}>{ocupado?'Activando…':'Registrar apertura y activar'}</button></ModalFormulario>}
 {datos.activa&&<><h2>Últimos 50 documentos contabilizados</h2><div className="table-wrap"><table><thead><tr><th>Fecha</th><th>Origen / documento</th><th>Variación GTQ</th><th>Importe contable GTQ</th><th>Asiento</th></tr></thead><tbody>{datos.ultimosDocumentos.map(d=><tr key={d.origen+d.documentoId}><td>{new Date(d.createdAtUtc).toLocaleString('es-GT',{timeZone:'America/Guatemala'})}</td><td>{d.origen}<br/>{d.documentoId}</td><td>{n(d.variacionValor,8)}</td><td>{n(d.importeContable,2)}</td><td>{d.asientoId??'Sin importe a centavos'}</td></tr>)}</tbody></table></div></>}
 </section>}</main>
}
