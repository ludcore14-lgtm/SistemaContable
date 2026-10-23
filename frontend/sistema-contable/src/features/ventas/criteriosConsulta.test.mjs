import test from 'node:test'
import assert from 'node:assert/strict'
import { consultarClientes, criteriosVacios } from './criteriosConsulta.ts'
const rows=[{codigo:'CLI-001',nombre:'José Luis Pérez López',primerNombre:'José',segundoNombre:'Luis',primerApellido:'Pérez',segundoApellido:'López',identificacion:'1234567K',tipoIdentificacion:'DPI',numeroIdentificacion:'1234567890101'},{codigo:'CLI-002',nombre:'Luis José López Pérez',primerNombre:'Luis',segundoNombre:'José',primerApellido:'López',segundoApellido:'Pérez',identificacion:'CF',tipoIdentificacion:'Pasaporte',numeroIdentificacion:'P123'},{codigo:'PRV-001',nombre:'Proveedor Comercial',identificacion:'987654X'}]
test('Combina criterios por campo y respeta primer y segundo nombre y apellido',()=>{
 assert.deepEqual(consultarClientes(rows,{...criteriosVacios,primerNombre:'jose',segundoNombre:'luis',primerApellido:'perez'}).map(x=>x.codigo),['CLI-001'])
 assert.deepEqual(consultarClientes(rows,{...criteriosVacios,segundoNombre:'jose',segundoApellido:'perez'}).map(x=>x.codigo),['CLI-002'])
 assert.equal(consultarClientes(rows,{...criteriosVacios,primerNombre:'jose',primerApellido:'lopez'}).length,0)
})
test('Consulta NIT, código, DPI y pasaporte con guiones y combina tipo',()=>{
 assert.equal(consultarClientes(rows,{...criteriosVacios,nit:'1234567-K'})[0].codigo,'CLI-001')
 assert.equal(consultarClientes(rows,{...criteriosVacios,codigo:'cli001',numeroIdentificacion:'1234-56789-0101',tipoIdentificacion:'DPI'})[0].codigo,'CLI-001')
 assert.equal(consultarClientes(rows,{...criteriosVacios,numeroIdentificacion:'p-123',tipoIdentificacion:'DPI'}).length,0)
 assert.equal(consultarClientes(rows,{...criteriosVacios,numeroIdentificacion:'p-123',tipoIdentificacion:'Pasaporte'})[0].codigo,'CLI-002')
})
test('Permite consultar todos y proveedores o nombres anteriores',()=>{
 assert.equal(consultarClientes(rows,criteriosVacios).length,3)
 assert.equal(consultarClientes(rows,{...criteriosVacios,nombre:'comercial',nit:'987654-X'})[0].codigo,'PRV-001')
 assert.equal(consultarClientes([{codigo:'CLI-3',nombre:'Alejandro Amado'}],{...criteriosVacios,primerNombre:'Alejandro',primerApellido:'Amado'}).length,1)
})
