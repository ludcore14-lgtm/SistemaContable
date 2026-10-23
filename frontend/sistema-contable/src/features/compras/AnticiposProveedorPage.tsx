import {nuevoId} from '../../utils/identificadores'
import { sinCerosDecimales } from '../../utils/numeros'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import ConsultaProveedor from '../../components/ConsultaProveedor'
import type { ProveedorConsulta } from '../../components/ConsultaProveedor'
import { useEffect, useState } from 'react'
import ReferenciaBanguat from '../../components/ReferenciaBanguat'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
import { parseAnticipo } from './importesAnticipo'
import { textoValor as n } from '../inventario/importesValoracion'

type Cuenta = { id: string; codigo: string; nombre: string }
type Factura = { id: string; proveedorId: string; referencia: string; moneda: string; pendiente: string }
type Opciones = { fecha: string; proveedores: ProveedorConsulta[]; cuentasSalida: Cuenta[]; cuentasAnticipo: Cuenta[]; facturas: Factura[] }
type Aplicacion = { id: string; facturaId: string; fecha: string; importe: string; revertida: boolean }
type Anticipo = { id: string; proveedorId: string; proveedor: string; fecha: string; moneda: string; referencia: string; importe: string; disponible: string; revertido: boolean; aplicaciones: Aplicacion[] }
type Historial = { total: number; items: Anticipo[] }
type Previa = { huella: string; registrado: boolean; proveedor?: string; moneda?: string; importe?: string; importeGtq?: string; anticipo?: string; factura?: string; anticipoConsumidoGtq?: string; deudaCanceladaGtq?: string; diferenciaGtq?: string; referencia?: string; motivo?: string; lineas?: { cuentaContableId: string; debe: string; haber: string }[]; debe?: string; haber?: string }
type Operacion = { tipo: 'registro' | 'aplicacion' | 'reversion'; ruta: string; datos: Record<string, unknown>; previa: Previa }

export default function AnticiposProveedorPage() {
  const empresa = obtenerSesion()!.empresaId
  const base = `/api/empresas/${empresa}/anticipos-proveedor`
  const [opciones, setOpciones] = useState<Opciones | null>(null)
  const [historial, setHistorial] = useState<Historial>({ total: 0, items: [] })
  const [pagina, setPagina] = useState(1)
  const [ocupado, setOcupado] = useState(false)
  const [error, setError] = useState('')
  const [exito, setExito] = useState('')
  const [operacion, setOperacion] = useState<Operacion | null>(null)
  const [registro, setRegistro] = useState({ proveedorId: '', fecha: '', moneda: 'GTQ', cuentaAnticipoId: '', cuentaSalidaId: '', referencia: '', metodo: 'Transferencia', importe: '', tipoCambio: '1' })
  const [seleccion, setSeleccion] = useState<Anticipo | null>(null)
  const [aplicacion, setAplicacion] = useState({ facturaId: '', fecha: '', importe: '' })
  const [reversion, setReversion] = useState<{ anticipoId?: string; aplicacionId?: string; etiqueta: string } | null>(null)
  const [fechaReversion, setFechaReversion] = useState('')
  const [motivo, setMotivo] = useState('')

  useEffect(() => {
    const abort = new AbortController()
    Promise.all([request<Opciones>(base + '/opciones', { signal: abort.signal }, parseAnticipo), request<Historial>(base + `?pagina=${pagina}`, { signal: abort.signal }, parseAnticipo)])
      .then(([o, h]) => { setOpciones(o); setHistorial({ ...h, total: Number(h.total) }); setRegistro(r => ({ ...r, fecha: r.fecha || o.fecha })); setAplicacion(a => ({ ...a, fecha: a.fecha || o.fecha })); setFechaReversion(f => f || o.fecha) })
      .catch((e: Error) => { if (!abort.signal.aborted) setError(e.message) })
    return () => abort.abort()
  }, [base, pagina])

  async function refrescar() {
    const [o, h] = await Promise.all([request<Opciones>(base + '/opciones', {}, parseAnticipo), request<Historial>(base + `?pagina=${pagina}`, {}, parseAnticipo)])
    setOpciones(o); setHistorial({ ...h, total: Number(h.total) })
    setSeleccion(a => a ? h.items.find(x => x.id === a.id) ?? null : null)
  }
  async function revisar(tipo: Operacion['tipo'], ruta: string, datos: Record<string, unknown>) {
    setOcupado(true); setError(''); setExito('')
    try {
      const payload = { ...datos, solicitudId: nuevoId() }
      const previa = await request<Previa>(base + ruta + '/vista-previa', { method: 'POST', body: JSON.stringify(payload) }, parseAnticipo)
      setOperacion({ tipo, ruta, datos: payload, previa })
    } catch (e) { setError((e as Error).message) } finally { setOcupado(false) }
  }
  async function confirmar() {
    if (!operacion) return
    setOcupado(true); setError('')
    try {
      await request(base + operacion.ruta, { method: 'POST', body: JSON.stringify({ ...operacion.datos, huellaEsperada: operacion.previa.huella }) })
      setExito('Operación registrada correctamente.'); setOperacion(null); setReversion(null)
      if (operacion.tipo === 'registro') setRegistro(r => ({ ...r, referencia: '', importe: '' }))
      if (operacion.tipo === 'aplicacion') setAplicacion(a => ({ ...a, importe: '' }))
      try { await refrescar() } catch (e) { setError('El registro se completó. No se pudo actualizar la consulta: ' + (e as Error).message) }
    } catch (e) { setError((e as Error).message) } finally { setOcupado(false) }
  }
  const bloqueado = ocupado || operacion !== null
  const cuentas = opciones?.cuentasAnticipo.filter(c => c.codigo === (registro.moneda === 'GTQ' ? '1.1.6.1' : '1.1.6.2') || c.codigo.startsWith((registro.moneda === 'GTQ' ? '1.1.6.1' : '1.1.6.2') + '.')) ?? []
  return <main className="app-shell documento-operacion"><h1>Anticipos a proveedores</h1>
    <p>Registra un anticipo sin factura y aplícalo cuando exista una deuda del mismo proveedor y moneda.</p>
    {error && <p role="alert">{error}</p>}{exito && <p role="status">{exito}</p>}
    {puede('compras.anticipos.crear') && <section><h2>Registrar anticipo</h2>
      <ModalFormulario titulo="Registrar anticipo" inicialmenteAbierto={false}><form onSubmit={e => { e.preventDefault(); void revisar('registro', '', registro) }}><fieldset disabled={bloqueado}>
        <ConsultaProveedor proveedores={opciones?.proveedores??[]} seleccionado={registro.proveedorId} seleccionar={p=>setRegistro(r=>({...r,proveedorId:p.id}))}/>
        <label>Fecha<input required type="date" max={opciones?.fecha} value={registro.fecha} onChange={e => setRegistro(r => ({ ...r, fecha: e.target.value, tipoCambio: r.moneda === 'GTQ' ? '1' : '' }))} /></label>
        <label>Moneda<select value={registro.moneda} onChange={e => setRegistro(r => ({ ...r, moneda: e.target.value, cuentaAnticipoId: '', tipoCambio: e.target.value === 'GTQ' ? '1' : '' }))}><option>GTQ</option><option>USD</option></select></label>
        <label>Importe<input required type="number" min="0.01" step="0.01" value={registro.importe} onChange={e => setRegistro(r => ({ ...r, importe: e.target.value }))} /></label>
        {registro.moneda === 'USD' && <><label>Tipo de cambio documentado<input required type="number" min="0.000001" max="9999.999999" step="0.000001" value={registro.tipoCambio} onChange={e => setRegistro(r => ({ ...r, tipoCambio: e.target.value }))} /></label><ReferenciaBanguat empresaId={empresa} fecha={registro.fecha} tasa={registro.tipoCambio} disabled={bloqueado} onChange={tipoCambio => setRegistro(r => ({ ...r, tipoCambio }))} /></>}
        <label>Cuenta de anticipos<select required value={registro.cuentaAnticipoId} onChange={e => setRegistro(r => ({ ...r, cuentaAnticipoId: e.target.value }))}><option value="">Seleccionar</option>{cuentas.map(c => <option key={c.id} value={c.id}>{c.codigo} · {c.nombre}</option>)}</select></label>
        {!cuentas.length && <p>Configura una cuenta activa de movimiento de anticipos {registro.moneda} en el plan de cuentas.</p>}
        <label>Caja/Banco GTQ<select required value={registro.cuentaSalidaId} onChange={e => setRegistro(r => ({ ...r, cuentaSalidaId: e.target.value }))}><option value="">Seleccionar</option>{opciones?.cuentasSalida.map(c => <option key={c.id} value={c.id}>{c.codigo} · {c.nombre}</option>)}</select></label>
        <label>Medio<select value={registro.metodo} onChange={e => setRegistro(r => ({ ...r, metodo: e.target.value }))}><option>Transferencia</option><option>Cheque</option><option>Efectivo</option></select></label>
        <label>Comprobante<input required maxLength={100} value={registro.referencia} onChange={e => setRegistro(r => ({ ...r, referencia: e.target.value }))} /></label>
        <button disabled={!opciones}>Revisar anticipo</button>
      </fieldset></form></ModalFormulario>
      <p>Los anticipos USD se desembolsan desde tesorería GTQ al tipo de cambio documentado.</p>
    </section>}
    <section><h2>Historial y saldo disponible</h2><p>{sinCerosDecimales(historial.total)} anticipos · página {pagina}</p>
      <table><thead><tr><th>Fecha</th><th>Proveedor / comprobante</th><th>Moneda</th><th>Importe</th><th>Disponible</th><th>Acciones</th></tr></thead><tbody>{historial.items.map(a => <tr key={a.id}><td>{a.fecha}</td><td>{a.proveedor} · {a.referencia}</td><td>{a.moneda}</td><td>{n(a.importe, 2)}</td><td>{a.revertido ? 'Revertido' : n(a.disponible, 2)}</td><td>
        <button disabled={bloqueado} onClick={() => { setSeleccion(a); setAplicacion(x => ({ ...x, facturaId: '', importe: '' })); setReversion(null) }}>Ver aplicaciones</button>
        {!a.revertido && puede('compras.anticipos.revertir') && <button disabled={bloqueado || a.aplicaciones.some(x => !x.revertida)} onClick={() => { setReversion({ anticipoId: a.id, etiqueta: a.referencia }); setMotivo('') }}>Revertir anticipo</button>}
      </td></tr>)}</tbody></table>
      <button disabled={bloqueado || pagina === 1} onClick={() => setPagina(p => p - 1)}>Anterior</button><button disabled={bloqueado || pagina * 50 >= historial.total} onClick={() => setPagina(p => p + 1)}>Siguiente</button>
    </section>
    {seleccion && <section><h2>Aplicaciones · {seleccion.referencia}</h2><p>{seleccion.proveedor} · {seleccion.moneda} · disponible {n(seleccion.revertido ? 0 : seleccion.disponible, 2)}</p>
      {seleccion.aplicaciones.map(a => <p key={a.id}>{a.fecha} · {n(a.importe, 2)} · {a.revertida ? 'Revertida' : 'Vigente'} {!a.revertida && puede('compras.anticipos.revertir') && <button disabled={bloqueado} onClick={() => { setReversion({ aplicacionId: a.id, etiqueta: `Aplicación ${a.fecha} · ${n(a.importe, 2)}` }); setMotivo('') }}>Revertir aplicación</button>}</p>)}
      {!seleccion.revertido && Number(seleccion.disponible) > 0 && puede('compras.anticipos.aplicar') && <ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={true}><form onSubmit={e => { e.preventDefault(); void revisar('aplicacion', '/aplicaciones', { ...aplicacion, anticipoId: seleccion.id }) }}><fieldset disabled={bloqueado}>
        <label>Factura pendiente<select required value={aplicacion.facturaId} onChange={e => setAplicacion(a => ({ ...a, facturaId: e.target.value }))}><option value="">Seleccionar</option>{opciones?.facturas.filter(f => f.proveedorId === seleccion.proveedorId && f.moneda === seleccion.moneda).map(f => <option key={f.id} value={f.id}>{f.referencia} · saldo {n(f.pendiente, 2)}</option>)}</select></label>
        <label>Fecha<input required type="date" max={opciones?.fecha} value={aplicacion.fecha} onChange={e => setAplicacion(a => ({ ...a, fecha: e.target.value }))} /></label>
        <label>Importe a aplicar<input required type="number" min="0.01" step="0.01" value={aplicacion.importe} onChange={e => setAplicacion(a => ({ ...a, importe: e.target.value }))} /></label><button>Revisar aplicación</button>
      </fieldset></form></ModalFormulario>}
    </section>}
    {reversion && <section><h2>Reversión · {reversion.etiqueta}</h2><ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={true}><form onSubmit={e => { e.preventDefault(); void revisar('reversion', '/reversiones', { anticipoId: reversion.anticipoId, aplicacionId: reversion.aplicacionId, fecha: fechaReversion, motivo }) }}><fieldset disabled={bloqueado}>
      <label>Fecha<input required type="date" max={opciones?.fecha} value={fechaReversion} onChange={e => setFechaReversion(e.target.value)} /></label><label>Motivo<textarea required maxLength={300} value={motivo} onChange={e => setMotivo(e.target.value)} /></label><button>Revisar reversión</button>
    </fieldset></form></ModalFormulario></section>}
    {operacion && <section aria-label="Vista previa"><h2>Vista previa</h2>
      <p>{operacion.previa.proveedor ?? operacion.previa.anticipo ?? operacion.previa.referencia} {operacion.previa.factura && `· Factura ${operacion.previa.factura}`}</p>
      {operacion.previa.importe !== undefined && <p>Importe {operacion.previa.moneda}: {n(operacion.previa.importe, 2)}</p>}
      {operacion.tipo === 'registro' && <p>Debe anticipos {sinCerosDecimales(operacion.previa.debe)}: Q{n(operacion.previa.importeGtq!, 2)} · Haber Caja/Banco {sinCerosDecimales(operacion.previa.haber)}: Q{n(operacion.previa.importeGtq!, 2)}</p>}
      {operacion.tipo === 'aplicacion' && <p>Debe Cuentas por Pagar: Q{n(operacion.previa.deudaCanceladaGtq!, 2)} · Haber anticipos: Q{n(operacion.previa.anticipoConsumidoGtq!, 2)} · Diferencia: Q{n(operacion.previa.diferenciaGtq!, 2)}</p>}
      {operacion.tipo === 'reversion' && <><p>{operacion.previa.motivo}</p><p>Se registrará el asiento inverso.</p><table><thead><tr><th>Debe GTQ</th><th>Haber GTQ</th></tr></thead><tbody>{operacion.previa.lineas?.map((l, i) => <tr key={i}><td>{n(l.debe, 2)}</td><td>{n(l.haber, 2)}</td></tr>)}</tbody></table></>}
      <button disabled={ocupado} onClick={() => void confirmar()}>{ocupado ? 'Confirmando…' : 'Confirmar'}</button><button disabled={ocupado} onClick={() => setOperacion(null)}>Volver a revisar</button>
    </section>}
  </main>
}
