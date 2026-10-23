import { useState } from 'react'
import { criteriosVacios } from '../features/ventas/criteriosConsulta'
import type { CriteriosCliente } from '../features/ventas/criteriosConsulta'
import '../features/ventas/consultaCliente.css'
export default function ConsultaCriterios({ entidad, consultar }: { entidad: 'Cliente' | 'Proveedor'; consultar: (criterios: CriteriosCliente | null) => void }) {
 const plural = entidad === 'Proveedor' ? 'proveedores' : 'clientes'
 const [campos, setCampos] = useState<CriteriosCliente>({ ...criteriosVacios })
 const etiquetas: { campo: keyof CriteriosCliente; etiqueta: string }[] = [
  { campo: 'codigo', etiqueta: 'Código' }, { campo: 'nombre', etiqueta: 'Nombre completo o razón social' },
  { campo: 'primerNombre', etiqueta: 'Primer nombre' }, { campo: 'segundoNombre', etiqueta: 'Segundo nombre' },
  { campo: 'primerApellido', etiqueta: 'Primer apellido' }, { campo: 'segundoApellido', etiqueta: 'Segundo apellido' },
  { campo: 'nit', etiqueta: 'NIT / identificación' }, { campo: 'numeroIdentificacion', etiqueta: 'Número de DPI o pasaporte' },
 ]
 return <section className="consulta-cliente" aria-label={`Consultar ${plural}`} onKeyDown={e => { if (e.key === 'Enter' && (e.target instanceof HTMLInputElement || e.target instanceof HTMLSelectElement)) { e.preventDefault(); consultar({ ...campos }) } }}>
 <h3>Consultar {plural}</h3><p>Completa los campos que conoces y pulsa Consultar. Los campos vacíos permiten consultar todos los registros.</p>
 <div className="consulta-cliente-campos">{etiquetas.filter(x => entidad === 'Cliente' || ['codigo', 'nombre', 'nit'].includes(x.campo)).map(({ campo, etiqueta }) => <label key={campo}>{etiqueta}<input maxLength={200} value={campos[campo]} onChange={e => { setCampos({ ...campos, [campo]: e.target.value }); consultar(null) }}/></label>)}
 {entidad === 'Cliente' && <label>Tipo de identificación<select value={campos.tipoIdentificacion} onChange={e => { setCampos({ ...campos, tipoIdentificacion: e.target.value }); consultar(null) }}><option value="">Cualquiera</option><option>DPI</option><option>Pasaporte</option></select></label>}</div>
 <div className="consulta-cliente-acciones"><button type="button" onClick={() => consultar({ ...campos })}>Consultar</button><button type="button" onClick={() => { setCampos({ ...criteriosVacios }); consultar(null) }}>Limpiar campos</button></div>
 </section>
}

