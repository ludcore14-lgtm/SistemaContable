import ConsultaCliente from '../features/ventas/ConsultaCliente'
export type ProveedorConsulta = { id: string; codigo: string; nombre: string; identificacion?: string | null; monedaPreferida?: string }
export default function ConsultaProveedor<T extends ProveedorConsulta>({ proveedores, seleccionado, seleccionar }: { proveedores: T[]; seleccionado: string; seleccionar: (proveedor: T) => void }) {
 return <ConsultaCliente entidad="Proveedor" clientes={proveedores} seleccionado={seleccionado} seleccionar={seleccionar}/>
}
