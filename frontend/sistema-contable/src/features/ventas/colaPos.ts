export type ClienteBorradorPos = {
  tipoCliente: string; primerNombre: string; segundoNombre: string; primerApellido: string; segundoApellido: string;
  nombre: string; identificacion: string; tipoIdentificacion: string; numeroIdentificacion: string;
  monedaPreferida: string; correo: string; telefono: string; direccion: string; direccionEntrega: string;
  condicionPago: string; diasCredito: number; limiteCredito: string; activo: boolean;
}
export type VentaPendientePos = {
  id: string; empresaId: string; usuarioId: string; creada: string; payload: Record<string, unknown>;
  total: string; clienteNombre: string;
  clienteBorrador: ClienteBorradorPos | null; clienteId: string | null; factura: Record<string, unknown> | null;
  estado: 'pendiente' | 'conflicto' | 'sincronizada'; detalle: string;
}
const DB = 'kensei-pos-local-v1', STORE = 'ventas-pendientes', OPCIONES='opciones-pos'
function abrir(): Promise<IDBDatabase> { return new Promise((resolve,reject) => { const r=indexedDB.open(DB,2);r.onupgradeneeded=()=>{if(!r.result.objectStoreNames.contains(STORE))r.result.createObjectStore(STORE,{keyPath:'id'});if(!r.result.objectStoreNames.contains(OPCIONES))r.result.createObjectStore(OPCIONES,{keyPath:'clave'})};r.onsuccess=()=>resolve(r.result);r.onerror=()=>reject(r.error) }) }
async function operar<T>(nombre:string,modo:IDBTransactionMode,fn:(store:IDBObjectStore,done:(value:T)=>void,fail:(error:unknown)=>void)=>void):Promise<T>{const db=await abrir();return new Promise((resolve,reject)=>{const tx=db.transaction(nombre,modo);fn(tx.objectStore(nombre),resolve,reject);tx.oncomplete=()=>db.close();tx.onerror=()=>{db.close();reject(tx.error)};tx.onabort=()=>{db.close();reject(tx.error)}})}
export const guardarPendientePos=(v:VentaPendientePos)=>operar<void>(STORE,'readwrite',(s,ok,fail)=>{const r=s.put(v);r.onsuccess=()=>ok();r.onerror=()=>fail(r.error)})
export const listarPendientesPos=(empresaId:string,usuarioId:string)=>operar<VentaPendientePos[]>(STORE,'readonly',(s,ok,fail)=>{const r=s.getAll();r.onsuccess=()=>ok((r.result as VentaPendientePos[]).filter(x=>x.empresaId===empresaId&&x.usuarioId===usuarioId));r.onerror=()=>fail(r.error)})
export const obtenerPendientePos=(id:string)=>operar<VentaPendientePos|undefined>(STORE,'readonly',(s,ok,fail)=>{const r=s.get(id);r.onsuccess=()=>ok(r.result);r.onerror=()=>fail(r.error)})
export const eliminarPendientePos=(id:string)=>operar<void>(STORE,'readwrite',(s,ok,fail)=>{const r=s.delete(id);r.onsuccess=()=>ok();r.onerror=()=>fail(r.error)})
export const guardarOpcionesPos=(empresaId:string,usuarioId:string,opciones:unknown)=>operar<void>(OPCIONES,'readwrite',(s,ok,fail)=>{const r=s.put({clave:`${empresaId}:${usuarioId}`,opciones,guardado:new Date().toISOString()});r.onsuccess=()=>ok();r.onerror=()=>fail(r.error)})
export const leerOpcionesPos=(empresaId:string,usuarioId:string)=>operar<{opciones:unknown;guardado:string}|undefined>(OPCIONES,'readonly',(s,ok,fail)=>{const r=s.get(`${empresaId}:${usuarioId}`);r.onsuccess=()=>ok(r.result);r.onerror=()=>fail(r.error)})
export async function cantidadesPendientesPos(empresaId:string,bodegaId:string):Promise<Record<string,number>>{const ventas=await operar<VentaPendientePos[]>(STORE,'readonly',(s,ok,fail)=>{const r=s.getAll();r.onsuccess=()=>ok((r.result as VentaPendientePos[]).filter(x=>x.empresaId===empresaId));r.onerror=()=>fail(r.error)}),cantidades:Record<string,number>={};for(const v of ventas){if(v.estado==='sincronizada'||v.payload.bodegaId!==bodegaId)continue;const lineas=v.payload.lineas;if(!Array.isArray(lineas))continue;for(const l of lineas){if(!l||typeof l!=='object')continue;const linea=l as {articuloId?:unknown;cantidad?:unknown};if(typeof linea.articuloId==='string')cantidades[linea.articuloId]=(cantidades[linea.articuloId]??0)+Number(linea.cantidad??0)}}return cantidades}
export function nombreClienteBorrador(c:ClienteBorradorPos){return c.tipoCliente==='Persona'?[c.primerNombre,c.segundoNombre,c.primerApellido,c.segundoApellido].filter(Boolean).join(' '):c.nombre.trim()}
