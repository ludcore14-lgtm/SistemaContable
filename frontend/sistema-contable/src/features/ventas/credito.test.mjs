import test from 'node:test'
import assert from 'node:assert/strict'
import { leerClientes, enviarCliente } from './credito.ts'
test('Crédito conserva centavos máximos al leer y enviar sin alterar texto',()=>{
 const texto='[{"limiteCredito":9999999999999999.99,"nombre":"limiteCredito: 12.34"}]'
 const rows=leerClientes(texto)
 assert.equal(rows[0].limiteCredito,'9999999999999999.99')
 assert.equal(rows[0].nombre,'limiteCredito: 12.34')
 assert.equal(enviarCliente(rows[0]),'{"limiteCredito":9999999999999999.99,"nombre":"limiteCredito: 12.34"}')
 assert.equal(enviarCliente({limiteCredito:'0005.20'}),'{"limiteCredito":5.20}')
})
test('Crédito rechaza precisión excesiva, negativos y texto inválido',()=>{
 for(const limiteCredito of ['1.001','-1','1e2','NaN','1,000','10000000000000000','']) assert.throws(()=>enviarCliente({limiteCredito}))
})
