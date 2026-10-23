import {nuevoId} from '../../utils/identificadores'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import ConsultaProveedor from '../../components/ConsultaProveedor'
import { useEffect, useState } from 'react'
import { request } from '../../api/client'
import { obtenerSesion, puede } from '../../api/sesion'
import { textoValor as n } from '../inventario/importesValoracion'

type Reporte = {
  proveedor: {
    codigo: string
    nombre: string
  }
  desde: string
  hasta: string
  moneda: string
  anticiposDisponibles: string
  saldoInicial: string
  saldoFinal: string
  vencido: string
  items: {
    id: string
    fecha: string
    tipo: string
    referencia: string
    factura: string
    cargo: string
    abono: string
    saldo: string
    asientoNumero: number
  }[]
  pendientes: {
    referencia: string
    vencimiento: string
    saldo: string
    diasVencidos: number
  }[]
}

type OpcionesSaldoProveedor = {
  fecha: string
  proveedor: {
    id: string
    codigo: string
    nombre: string
  }
  moneda: string
  totalCreditos: number
  creditos: {
    notaCreditoId: string
    notaCredito: string
    facturaOrigenId: string
    facturaOrigen: string
    fecha: string
    saldoDisponible: number
  }[]
  totalFacturas: number
  facturas: {
    id: string
    referencia: string
    fechaContable: string
    vencimiento: string
    saldoPendiente: number
  }[]
}

type CreditoSaldo =
  OpcionesSaldoProveedor['creditos'][number]

type VistaPreviaAplicacion = {
  registrado: boolean
  huella: string
  notaCredito: string
  facturaOrigen: string
  facturaDestino: string
  proveedor: string
  moneda: string
  importe: number
  saldoFavorDisponible: number
  saldoFavorPosterior: number
  saldoDestino: number
  saldoDestinoPosterior: number
}

export default function EstadoProveedorPage() {
  const [opcionesSaldo, setOpcionesSaldo] =
    useState<OpcionesSaldoProveedor | null>(null)

  const [cargandoSaldos, setCargandoSaldos] =
    useState(false)

  const puedeVerSaldos =
    puede('compras.saldos.ver')

  const puedeAplicarSaldos =
    puede('compras.saldos.aplicar')

  const [creditoSeleccionado, setCreditoSeleccionado] =
    useState<CreditoSaldo | null>(null)

  const [facturaDestinoId, setFacturaDestinoId] =
    useState('')

  const [importeAplicar, setImporteAplicar] =
    useState('')

  const [fechaAplicacion, setFechaAplicacion] =
    useState('')

  const [solicitudAplicacionId, setSolicitudAplicacionId] =
    useState('')

  const [vistaPreviaAplicacion, setVistaPreviaAplicacion] =
    useState<VistaPreviaAplicacion | null>(null)

  const [procesandoAplicacion, setProcesandoAplicacion] =
    useState(false)

  const [mensajeAplicacion, setMensajeAplicacion] =
    useState('')

  const base =
    `/api/empresas/${obtenerSesion()?.empresaId}/estado-proveedor`

  const [op, setOp] = useState<{
    fecha: string
    proveedores: {
      id: string
      codigo: string
      nombre: string
      identificacion: string | null
      monedaPreferida: string
    }[]
  } | null>(null)

  const [form, setForm] = useState({
    proveedorId: '',
    desde: '',
    hasta: '',
    moneda: 'GTQ'
  })

  const [datos, setDatos] =
    useState<Reporte | null>(null)

  const [error, setError] =
    useState('')

  const [busy, setBusy] =
    useState(false)

  useEffect(() => {
    const c = new AbortController()

    request<NonNullable<typeof op>>(
      base + '/opciones',
      { signal: c.signal }
    )
      .then(o => {
        if (!c.signal.aborted) {
          setOp(o)

          setForm(f => ({
            ...f,
            desde: o.fecha.slice(0, 7) + '-01',
            hasta: o.fecha
          }))
        }
      })
      .catch(e => {
        if (!c.signal.aborted) {
          setError(e.message)
        }
      })

    return () => c.abort()
  }, [base])

  function abrirAplicacion(
    credito: CreditoSaldo
  ) {
    setCreditoSeleccionado(credito)
    setFacturaDestinoId('')
    setImporteAplicar(
      credito.saldoDisponible.toFixed(2)
    )
    setFechaAplicacion(
      opcionesSaldo?.fecha ?? form.hasta
    )
    setSolicitudAplicacionId(
      nuevoId()
    )
    setVistaPreviaAplicacion(null)
    setMensajeAplicacion('')
    setError('')
  }

  function cancelarAplicacion() {
    setCreditoSeleccionado(null)
    setFacturaDestinoId('')
    setImporteAplicar('')
    setFechaAplicacion('')
    setSolicitudAplicacionId('')
    setVistaPreviaAplicacion(null)
  }

  async function generarVistaPreviaAplicacion() {
    if (
      !creditoSeleccionado ||
      !facturaDestinoId ||
      !fechaAplicacion ||
      !solicitudAplicacionId
    ) {
      setError(
        'Completa los datos de la aplicación.'
      )
      return
    }

    const importe =
      Number(importeAplicar)

    if (
      !Number.isFinite(importe) ||
      importe <= 0
    ) {
      setError(
        'Ingresa un importe válido mayor que cero.'
      )
      return
    }

    setProcesandoAplicacion(true)
    setError('')
    setMensajeAplicacion('')
    setVistaPreviaAplicacion(null)

    try {
      const resultado =
        await request<VistaPreviaAplicacion>(
          `/api/empresas/${obtenerSesion()?.empresaId}/aplicaciones-saldo-proveedor/vista-previa`,
          {
            method: 'POST',
            body: JSON.stringify({
              solicitudId:
                solicitudAplicacionId,

              notaCreditoId:
                creditoSeleccionado.notaCreditoId,

              facturaDestinoId,

              fecha:
                fechaAplicacion,

              importe
            })
          }
        )

      setVistaPreviaAplicacion(
        resultado
      )
    } catch (e) {
      setError(
        e instanceof Error
          ? e.message
          : 'No se pudo generar la vista previa.'
      )
    } finally {
      setProcesandoAplicacion(false)
    }
  }

  async function confirmarAplicacion() {
    if (
      !creditoSeleccionado ||
      !vistaPreviaAplicacion ||
      !facturaDestinoId ||
      !fechaAplicacion ||
      !solicitudAplicacionId
    ) {
      setError(
        'Primero genera una vista previa válida.'
      )
      return
    }

    const importe =
      Number(importeAplicar)

    if (
      !Number.isFinite(importe) ||
      importe <= 0
    ) {
      setError(
        'Ingresa un importe válido mayor que cero.'
      )
      return
    }

    setProcesandoAplicacion(true)
    setError('')
    setMensajeAplicacion('')

    try {
      const resultado =
        await request<VistaPreviaAplicacion>(
          `/api/empresas/${obtenerSesion()?.empresaId}/aplicaciones-saldo-proveedor`,
          {
            method: 'POST',
            body: JSON.stringify({
              solicitudId:
                solicitudAplicacionId,

              notaCreditoId:
                creditoSeleccionado.notaCreditoId,

              facturaDestinoId,

              fecha:
                fechaAplicacion,

              importe,

              huellaEsperada:
                vistaPreviaAplicacion.huella
            })
          }
        )

      const mensaje =
        `Saldo aplicado correctamente. Se aplicaron ${n(
          resultado.importe,
          2
        )} ${resultado.moneda} de ${
          resultado.notaCredito
        } a ${
          resultado.facturaDestino
        }.`

      // Desde este punto la operación ya quedó registrada.
      // Mostramos el éxito inmediatamente y cerramos el formulario
      // antes de intentar actualizar los datos de la pantalla.
      cancelarAplicacion()
      setMensajeAplicacion(mensaje)

      try {
        const reporte =
          await request<Reporte>(
            base +
            '?' +
            new URLSearchParams(form)
          )

        setDatos(reporte)

        if (puedeVerSaldos) {
          await consultarSaldos(
            form.proveedorId,
            form.moneda
          )
        }
      } catch {
        // La aplicación sí fue registrada. Un fallo de refresco
        // no debe presentarse como un fallo de la operación.
        setMensajeAplicacion(
          mensaje +
          ' La aplicación fue registrada, pero no se pudo actualizar la pantalla automáticamente. Presiona Consultar estado de cuenta para refrescar los datos.'
        )
      }
    } catch (e) {
      setError(
        e instanceof Error
          ? e.message
          : 'No se pudo confirmar la aplicación del saldo.'
      )
    } finally {
      setProcesandoAplicacion(false)
    }
  }

  async function consultarSaldos(
    proveedorId: string,
    moneda: string
  ) {
    if (
      !puedeVerSaldos ||
      !proveedorId
    ) {
      setOpcionesSaldo(null)
      return
    }

    setCargandoSaldos(true)

    try {
      const params =
        new URLSearchParams({
          proveedorId,
          moneda
        })

      const resultado =
        await request<OpcionesSaldoProveedor>(
          `/api/empresas/${obtenerSesion()?.empresaId}/aplicaciones-saldo-proveedor/opciones?${params}`
        )

      setOpcionesSaldo(resultado)
    } catch (e) {
      setOpcionesSaldo(null)

      setError(
        e instanceof Error
          ? e.message
          : 'No se pudieron consultar los saldos a favor.'
      )
    } finally {
      setCargandoSaldos(false)
    }
  }

  async function consultar() {
    setBusy(true)
    setError('')
    setMensajeAplicacion('')
    setDatos(null)
    setOpcionesSaldo(null)
    cancelarAplicacion()

    try {
      const reporte =
        await request<Reporte>(
          base +
          '?' +
          new URLSearchParams(form)
        )

      setDatos(reporte)

      if (puedeVerSaldos) {
        await consultarSaldos(
          form.proveedorId,
          form.moneda
        )
      }
    } catch (e) {
      setError(
        e instanceof Error
          ? e.message
          : 'No se pudo consultar.'
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="app-shell documento-operacion">
      <header>
        <p>Compras</p>

        <h1>
          Estado de cuenta por proveedor
        </h1>

        <p>
          Facturas, pagos y reversiones
          en su moneda original. El saldo
          inicial incluye movimientos
          anteriores al período.
        </p>
      </header>

      {error && (
        <p
          role="alert"
          className="error"
        >
          {error}
        </p>
      )}

      {mensajeAplicacion && (
        <p role="status">
          <strong>
            {mensajeAplicacion}
          </strong>
        </p>
      )}

      <ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={false}><section className="empresa-list">
        <fieldset disabled={busy}>
          <div className="form-grid">
            <ConsultaProveedor proveedores={op?.proveedores??[]} seleccionado={form.proveedorId} seleccionar={p=>{
              setForm({...form,proveedorId:p.id});setDatos(null);setOpcionesSaldo(null);cancelarAplicacion();setMensajeAplicacion('')
            }}/>
            <label>
              Desde

              <input
                type="date"
                value={form.desde}
                max={form.hasta}
                onChange={e => {
                  setForm({
                    ...form,
                    desde: e.target.value
                  })

                  setDatos(null)
                  setMensajeAplicacion('')
                }}
              />
            </label>

            <label>
              Hasta / fecha de corte

              <input
                type="date"
                value={form.hasta}
                max={op?.fecha}
                onChange={e => {
                  setForm({
                    ...form,
                    hasta: e.target.value
                  })

                  setDatos(null)
                  setMensajeAplicacion('')
                }}
              />
            </label>

            <label>
              Moneda

              <select
                value={form.moneda}
                onChange={e => {
                  setForm({
                    ...form,
                    moneda: e.target.value
                  })

                  setDatos(null)
                  setOpcionesSaldo(null)
                  cancelarAplicacion()
                  setMensajeAplicacion('')
                }}
              >
                <option>GTQ</option>
                <option>USD</option>
              </select>
            </label>
          </div>

          <button
            disabled={
              !form.proveedorId ||
              !form.desde ||
              !form.hasta
            }
            onClick={() =>
              void consultar()
            }
          >
            {busy
              ? 'Consultando…'
              : 'Consultar estado de cuenta'}
          </button>
        </fieldset>
      </section></ModalFormulario>

      {datos && (
        <>
          <section className="empresa-list">
            <h2>
              {datos.proveedor.nombre}
              {' · '}
              {datos.moneda}
            </h2>

            <p>
              {datos.desde}
              {' a '}
              {datos.hasta}
            </p>

            <p>
              Saldo inicial:{' '}
              <strong>
                {n(
                  datos.saldoInicial,
                  2
                )}
              </strong>

              {' · '}

              Saldo al corte:{' '}
              <strong>
                {n(
                  datos.saldoFinal,
                  2
                )}
              </strong>

              {' · '}

              Anticipos disponibles: <strong>{n(datos.anticiposDisponibles, 2)}</strong>
              {' · '}
              Vencido al corte:{' '}
              <strong>
                {n(
                  datos.vencido,
                  2
                )}
              </strong>
            </p>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Fecha</th>
                    <th>Documento</th>
                    <th>Factura</th>
                    <th>Cargo</th>
                    <th>Abono</th>
                    <th>Saldo</th>
                    <th>Asiento</th>
                  </tr>
                </thead>

                <tbody>
                  {datos.items.map(m => (
                    <tr key={m.id}>
                      <td>{m.fecha}</td>

                      <td>
                        {m.tipo}
                        {' · '}
                        {m.referencia}
                      </td>

                      <td>
                        {m.factura}
                      </td>

                      <td>
                        {n(m.cargo, 2)}
                      </td>

                      <td>
                        {n(m.abono, 2)}
                      </td>

                      <td>
                        {n(m.saldo, 2)}
                      </td>

                      <td>
                        #{m.asientoNumero}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {!datos.items.length && (
              <p>
                No hay movimientos en
                este período.
              </p>
            )}

            <p>
              Un saldo negativo representa
              crédito a favor de tu empresa
              con el proveedor. Los cargos
              aumentan la deuda y los abonos
              la reducen. Las reversiones se
              muestran en su propia fecha.
              Este reporte incluye documentos
              de compras; los asientos manuales
              anteriores requieren conciliación
              separada.
            </p>
          </section>

          <section className="empresa-list">
            <h2>
              Facturas con saldo al corte
            </h2>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Factura</th>
                    <th>Vencimiento</th>

                    <th>
                      Saldo {datos.moneda}
                    </th>

                    <th>
                      Días vencidos
                    </th>
                  </tr>
                </thead>

                <tbody>
                  {datos.pendientes.map(
                    p => (
                      <tr
                        key={
                          p.referencia
                        }
                      >
                        <td>
                          {p.referencia}
                        </td>

                        <td>
                          {p.vencimiento}
                        </td>

                        <td>
                          {n(
                            p.saldo,
                            2
                          )}
                        </td>

                        <td>
                          {p.diasVencidos}
                        </td>
                      </tr>
                    )
                  )}
                </tbody>
              </table>
            </div>

            {!datos.pendientes.length && (
              <p>
                No hay facturas pendientes
                en esta moneda.
              </p>
            )}
          </section>

          {puedeVerSaldos && (
            <section className="empresa-list">
              <h2>
                Saldos a favor disponibles
              </h2>

              {cargandoSaldos ? (
                <p>
                  Consultando saldos a favor...
                </p>
              ) : opcionesSaldo ? (
                <>
                  {opcionesSaldo.creditos.length >
                  0 ? (
                    <div className="table-wrap">
                      <table>
                        <thead>
                          <tr>
                            <th>
                              Nota de crédito
                            </th>

                            <th>
                              Factura origen
                            </th>

                            <th>
                              Fecha
                            </th>

                            <th>
                              Disponible{' '}
                              {
                                opcionesSaldo.moneda
                              }
                            </th>

                            <th>
                              Acción
                            </th>
                          </tr>
                        </thead>

                        <tbody>
                          {opcionesSaldo.creditos.map(
                            c => (
                              <tr
                                key={
                                  c.notaCreditoId
                                }
                              >
                                <td>
                                  {
                                    c.notaCredito
                                  }
                                </td>

                                <td>
                                  {
                                    c.facturaOrigen
                                  }
                                </td>

                                <td>
                                  {c.fecha}
                                </td>

                                <td>
                                  {n(
                                    c.saldoDisponible,
                                    2
                                  )}
                                </td>

                                <td>
                                  {puedeAplicarSaldos ? (
                                    opcionesSaldo
                                      .facturas
                                      .length >
                                    0 ? (
                                      <button
                                        type="button"
                                        onClick={() =>
                                          abrirAplicacion(
                                            c
                                          )
                                        }
                                      >
                                        Aplicar saldo
                                      </button>
                                    ) : (
                                      <span>
                                        Sin facturas
                                        pendientes
                                      </span>
                                    )
                                  ) : (
                                    <span>
                                      Solo consulta
                                    </span>
                                  )}
                                </td>
                              </tr>
                            )
                          )}
                        </tbody>
                      </table>
                    </div>
                  ) : (
                    <p>
                      No hay saldos a favor
                      disponibles para este
                      proveedor en{' '}
                      {opcionesSaldo.moneda}.
                    </p>
                  )}

                  {opcionesSaldo.creditos.length >
                    0 &&
                    opcionesSaldo.facturas
                      .length === 0 && (
                      <p>
                        El proveedor tiene
                        saldo a favor, pero
                        actualmente no existen
                        facturas pendientes en{' '}
                        {
                          opcionesSaldo.moneda
                        }{' '}
                        a las que pueda
                        aplicarse.
                      </p>
                    )}

                  {creditoSeleccionado &&
                    opcionesSaldo.facturas
                      .length > 0 && (
                      <div>
                        <h3>
                          Aplicar saldo a favor
                        </h3>

                        <p>
                          Nota de crédito:{' '}
                          <strong>
                            {
                              creditoSeleccionado.notaCredito
                            }
                          </strong>

                          {' · '}

                          Factura origen:{' '}
                          <strong>
                            {
                              creditoSeleccionado.facturaOrigen
                            }
                          </strong>

                          {' · '}

                          Disponible:{' '}
                          <strong>
                            {n(
                              creditoSeleccionado.saldoDisponible,
                              2
                            )}{' '}
                            {
                              opcionesSaldo.moneda
                            }
                          </strong>
                        </p>

                        <fieldset
                          disabled={
                            procesandoAplicacion
                          }
                        >
                          <div className="form-grid">
                            <label>
                              Factura destino

                              <select
                                value={
                                  facturaDestinoId
                                }
                                onChange={e => {
                                  const id =
                                    e.target.value

                                  setFacturaDestinoId(
                                    id
                                  )

                                  setVistaPreviaAplicacion(
                                    null
                                  )

                                  const factura =
                                    opcionesSaldo.facturas.find(
                                      f =>
                                        f.id ===
                                        id
                                    )

                                  if (factura) {
                                    const maximo =
                                      Math.min(
                                        creditoSeleccionado.saldoDisponible,
                                        factura.saldoPendiente
                                      )

                                    setImporteAplicar(
                                      maximo.toFixed(
                                        2
                                      )
                                    )
                                  }
                                }}
                              >
                                <option value="">
                                  Selecciona factura
                                </option>

                                {opcionesSaldo.facturas.map(
                                  f => (
                                    <option
                                      key={
                                        f.id
                                      }
                                      value={
                                        f.id
                                      }
                                    >
                                      {
                                        f.referencia
                                      }
                                      {' · '}
                                      Pendiente{' '}
                                      {n(
                                        f.saldoPendiente,
                                        2
                                      )}{' '}
                                      {
                                        opcionesSaldo.moneda
                                      }
                                    </option>
                                  )
                                )}
                              </select>
                            </label>

                            <label>
                              Importe

                              <input
                                type="number"
                                min="0.01"
                                step="0.01"
                                value={
                                  importeAplicar
                                }
                                onChange={e => {
                                  setImporteAplicar(
                                    e.target
                                      .value
                                  )

                                  setVistaPreviaAplicacion(
                                    null
                                  )
                                }}
                              />
                            </label>

                            <label>
                              Fecha

                              <input
                                type="date"
                                value={
                                  fechaAplicacion
                                }
                                max={
                                  opcionesSaldo.fecha
                                }
                                onChange={e => {
                                  setFechaAplicacion(
                                    e.target
                                      .value
                                  )

                                  setVistaPreviaAplicacion(
                                    null
                                  )
                                }}
                              />
                            </label>
                          </div>

                          <button
                            type="button"
                            disabled={
                              !facturaDestinoId ||
                              !importeAplicar ||
                              !fechaAplicacion
                            }
                            onClick={() =>
                              void generarVistaPreviaAplicacion()
                            }
                          >
                            {procesandoAplicacion
                              ? 'Validando…'
                              : 'Vista previa'}
                          </button>

                          {' '}

                          <button
                            type="button"
                            onClick={
                              cancelarAplicacion
                            }
                          >
                            Cancelar
                          </button>
                        </fieldset>

                        {vistaPreviaAplicacion && (
                          <div>
                            <h3>
                              Vista previa
                            </h3>

                            <p>
                              Se aplicarán{' '}
                              <strong>
                                {n(
                                  vistaPreviaAplicacion.importe,
                                  2
                                )}{' '}
                                {
                                  vistaPreviaAplicacion.moneda
                                }
                              </strong>{' '}
                              a la factura{' '}
                              <strong>
                                {
                                  vistaPreviaAplicacion.facturaDestino
                                }
                              </strong>.
                            </p>

                            <div className="table-wrap">
                              <table>
                                <thead>
                                  <tr>
                                    <th>
                                      Documento
                                    </th>

                                    <th>
                                      Saldo actual
                                    </th>

                                    <th>
                                      Saldo posterior
                                    </th>
                                  </tr>
                                </thead>

                                <tbody>
                                  <tr>
                                    <td>
                                      Crédito ·{' '}
                                      {
                                        vistaPreviaAplicacion.facturaOrigen
                                      }
                                    </td>

                                    <td>
                                      {n(
                                        vistaPreviaAplicacion.saldoFavorDisponible,
                                        2
                                      )}
                                    </td>

                                    <td>
                                      {n(
                                        vistaPreviaAplicacion.saldoFavorPosterior,
                                        2
                                      )}
                                    </td>
                                  </tr>

                                  <tr>
                                    <td>
                                      Factura ·{' '}
                                      {
                                        vistaPreviaAplicacion.facturaDestino
                                      }
                                    </td>

                                    <td>
                                      {n(
                                        vistaPreviaAplicacion.saldoDestino,
                                        2
                                      )}
                                    </td>

                                    <td>
                                      {n(
                                        vistaPreviaAplicacion.saldoDestinoPosterior,
                                        2
                                      )}
                                    </td>
                                  </tr>
                                </tbody>
                              </table>
                            </div>

                            <p>
                              Esta operación
                              aplica un saldo a
                              favor existente.
                              No registra un pago
                              nuevo.
                            </p>

                            <button
                              type="button"
                              disabled={
                                procesandoAplicacion
                              }
                              onClick={() =>
                                void confirmarAplicacion()
                              }
                            >
                              {procesandoAplicacion
                                ? 'Confirmando…'
                                : 'Confirmar aplicación'}
                            </button>
                          </div>
                        )}
                      </div>
                    )}
                </>
              ) : (
                <p>
                  No se encontraron datos de
                  saldos a favor.
                </p>
              )}
            </section>
          )}
        </>
      )}
    </main>
  )
}