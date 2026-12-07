import LogoReporte from '../../components/LogoReporte'
import ModalOperacion from '../../components/ModalOperacion'
import { sinCerosDecimales } from '../../utils/numeros'
import { obtenerSesion } from '../../api/sesion'

export type FacturaPos = {
  id:string; numero:string; fecha:string; vencimiento:string; total:string; estado:string
  datos:{empresa:string;nitEmpresa:string|null;cliente:string;codigoCliente:string;identificacion:string|null;tipoIdentificacion:string|null;numeroIdentificacion:string|null;direccionFiscal:string|null;moneda:string;condicionPago:string;diasCredito:number;registradoPor:string|null;regimenIva:string;base:string;impuesto:string;observaciones:string|null;lineas:{codigo:string;nombre:string;unidad:string;cantidad:string;precio:string;descuento:string;importe:string}[]}
}

export default function FacturaPosModal({ factura, cerrar }: { factura: FacturaPos; cerrar: () => void }) {
  const ruta = `/api/empresas/${obtenerSesion()?.empresaId}/reportes/FacturaVenta?id=${factura.id}`
  const fecha = (s:string) => s.split('-').reverse().join('/')
  return <ModalOperacion correoReportePdf={ruta} correoClienteCodigo={factura.datos.codigoCliente} titulo={`Factura ${factura.numero}`} cerrar={cerrar}>
    <section className="empresa-list">
      <div className="reporte-imprimible documento-comercial">
        <LogoReporte/>
        <h2>{factura.datos.empresa}</h2><p>NIT {factura.datos.nitEmpresa ?? '—'}</p>
        <h3>Factura de venta {factura.numero}</h3>
        <p><strong>PENDIENTE DE CERTIFICACIÓN FEL</strong></p>
        <p>Documento interno sin validez fiscal hasta certificarse.</p>
        <p>Fecha {fecha(factura.fecha)} · {factura.datos.codigoCliente} · {factura.datos.cliente}</p>
        <p>NIT {factura.datos.identificacion ?? '—'}{factura.datos.numeroIdentificacion && ` · ${factura.datos.tipoIdentificacion} ${factura.datos.numeroIdentificacion}`}</p>
        <p>Dirección fiscal: {factura.datos.direccionFiscal ?? '—'}</p>
        <p>{factura.datos.condicionPago === 'Credito' ? `Crédito ${factura.datos.diasCredito} días · Vencimiento ${fecha(factura.vencimiento)}` : 'Contado'} · Moneda {factura.datos.moneda}</p>
        <p>Vendedor / usuario: {factura.datos.registradoPor ?? '—'} · Régimen: {factura.datos.regimenIva === 'Pequeno' ? 'Pequeño contribuyente' : 'General'}</p>
        <table><thead><tr><th>Artículo</th><th>Unidad</th><th>Cantidad</th><th>Precio final</th><th>Descuento %</th><th>Importe</th></tr></thead>
          <tbody>{factura.datos.lineas.map((l,i)=><tr key={i}><td>{l.codigo} · {l.nombre}</td><td>{l.unidad}</td><td>{sinCerosDecimales(l.cantidad)}</td><td>{sinCerosDecimales(l.precio)}</td><td>{sinCerosDecimales(l.descuento)}</td><td>{sinCerosDecimales(l.importe)}</td></tr>)}</tbody>
          <tfoot>{factura.datos.regimenIva !== 'Pequeno' && <><tr><th colSpan={5}>Base</th><td>{sinCerosDecimales(factura.datos.base)}</td></tr><tr><th colSpan={5}>IVA</th><td>{sinCerosDecimales(factura.datos.impuesto)}</td></tr></>}<tr><th colSpan={5}>Total {factura.datos.moneda}</th><td>{sinCerosDecimales(factura.total)}</td></tr></tfoot>
        </table>
        {factura.datos.regimenIva === 'Pequeno' && <p>No genera derecho a crédito fiscal.</p>}{factura.datos.observaciones && <p>{factura.datos.observaciones}</p>}
      </div>
    </section>
  </ModalOperacion>
}
