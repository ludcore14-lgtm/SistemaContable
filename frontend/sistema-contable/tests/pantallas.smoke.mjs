import {createServer} from 'vite'
import {readFileSync,writeFileSync} from 'node:fs'
import {webcrypto} from 'node:crypto'
import React from 'react'
import {renderToString} from 'react-dom/server'

// Renderizado inicial sin red ni escrituras, simulando las APIs disponibles por HTTP en LAN.
const storage=new Map()
globalThis.localStorage={getItem:k=>storage.get(k)??null,setItem:(k,v)=>storage.set(k,v),removeItem:k=>storage.delete(k)}
globalThis.window={addEventListener(){},removeEventListener(){},dispatchEvent(){},setInterval(){return 0},clearInterval(){},matchMedia:()=>({matches:false,addEventListener(){},removeEventListener(){}}),location:{origin:'http://192.168.0.21:8080',hostname:'192.168.0.21',protocol:'http:'},localStorage:globalThis.localStorage}
Object.defineProperty(globalThis,'crypto',{configurable:true,value:{getRandomValues:array=>webcrypto.getRandomValues(array)}})
globalThis.fetch=async()=>{throw new Error('La prueba de renderizado no permite solicitudes ni escrituras')}
const server=await createServer({server:{middlewareMode:true},appType:'custom',logLevel:'error'})
const results=[]
try{
 const sesion=await server.ssrLoadModule('/src/api/sesion.ts')
 sesion.guardarSesion({usuarioId:'00000000-0000-4000-8000-000000000001',nombre:'Usuario de prueba',nombreUsuario:'prueba',esSuperUsuario:true,token:'fixture',empresaId:'00000000-0000-4000-8000-000000000002',empresas:[{id:'00000000-0000-4000-8000-000000000002',nombre:'Empresa de prueba'}],permisos:[]})
 const app=readFileSync('src/App.tsx','utf8')
 const imports=[...app.matchAll(/import (\w+Page) from ['"](.+?)['"]/g)]
 for(const [,name,path] of imports){
  const variants=name==='RecursosHumanosPage'?['empleados','organizacion','contratos','solicitudes','asistencia','expediente','reclutamiento','desarrollo','nomina','auditoria'].map(vista=>({vista})):name==='CatalogoReportesPage'?[{'modulo':'Recursos Humanos'},{'modulo': 'Agenda'}, {'modulo': 'Clientes / proveedores'}, {'modulo': 'Ventas'}, {'modulo': 'Compras'}, {'modulo': 'Produccion'}, {'modulo': 'FEL'}, {'modulo': 'Contabilidad'}, {'modulo': 'Inventarios'}, {'modulo': 'Administracion'}, {'modulo': 'Consultas'}]:name==='ResumenPeriodoPage'?[{tipo:'Ventas'},{tipo:'Compras'}]:name==='DocumentosVentaPage'?[{tipo:'Cotizacion'},{tipo:'Orden'}]:name==='AdministracionPage'?[{vista:'usuarios'},{vista:'roles'}]:name==='InicioPage'?[{navegar(){}},{soloAgenda:true,navegar(){}}]:name==='MovimientosPage'?[{},{ajustes:true}]:[{}]
  for(const props of variants){const label=name+':'+JSON.stringify(props);try{const mod=await server.ssrLoadModule('/src/'+path.replace(/^\.\//,'')+'.tsx');const html=renderToString(React.createElement(mod.default,props));if(!html.trim())throw new Error('Render vacío');results.push({pantalla:label,ok:true});console.log('OK',label)}catch(e){results.push({pantalla:label,ok:false,error:e.message});console.log('FALLO',label,e.message)}}
 }
 const forms=[
  ['/src/features/ventas/VentaDirectaForm.tsx',{base:'/fixture',regimen:'General',registrada(){},ocupacion(){}}],
  ['/src/features/asientos/NuevoAsiento.tsx',{empresaId:'fixture',onClose(){},onSaved(){}}],
  ['/src/features/inventario/AjusteForm.tsx',{base:'/fixture',opciones:{articulos:[],bodegas:[]},existencias:[],deshabilitado:false,registrado(){}}],
  ['/src/features/inventario/CargaCatalogos.tsx',{empresa:'fixture',guardado(){}}],
  ['/src/features/inventario/CargaCostosIniciales.tsx',{guardado(){}}],
  ['/src/components/EnviarCorreo.tsx',{titulo:'Ejemplo'}],
 ]
 for(const [file,props] of forms){try{const mod=await server.ssrLoadModule(file);const html=renderToString(React.createElement(mod.default,props));if(!html.trim())throw new Error('Render vacío');results.push({pantalla:file,ok:true});console.log('OK',file)}catch(e){results.push({pantalla:file,ok:false,error:e.message});console.log('FALLO',file,e.message)}}
 const failed=results.filter(r=>!r.ok);console.log('TOTAL',results.length,'OK',results.length-failed.length,'FALLOS',failed.length)
 if(process.env.PANTALLAS_RESULTADO)writeFileSync(process.env.PANTALLAS_RESULTADO,JSON.stringify(results,null,2))
 if(failed.length)process.exitCode=1
}finally{await server.close()}
