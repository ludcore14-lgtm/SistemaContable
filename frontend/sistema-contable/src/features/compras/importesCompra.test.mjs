import { test } from 'node:test'
import assert from 'node:assert/strict'
import { parseCompra } from './importesCompra.ts'
test('Conserva total máximo y líneas monetarias sin perder centavos',()=>{
 const d=parseCompra('{"total":1,"items":[{"total":9999999999999999.99,"neto":9999999999999998.99,"iva":1.00,"totalGtq":9999999999999999.99}]}')
 assert.equal(Number(d.total),1)
 assert.equal(d.items[0].total,'9999999999999999.99')
 assert.equal(d.items[0].neto,'9999999999999998.99')
 assert.equal(d.items[0].iva,'1.00')
})
test('No transforma cifras dentro de referencias o textos de factura',()=>{
 const referencia='Factura con "total":123.45 y "iva":12'
 assert.equal(parseCompra(JSON.stringify({referencia})).referencia,referencia)
})

test('Saldos y diferencias de pagos mantienen centavos exactos',()=>{
 const d=parseCompra('{"pagado":9999999999999999.98,"saldoPendiente":0.01,"saldoPosterior":0.00,"importe":0.01,"salidaGtq":0.02,"deudaCanceladaGtq":0.03,"diferenciaGtq":-0.01}')
 assert.equal(d.pagado,'9999999999999999.98')
 assert.equal(d.saldoPendiente,'0.01')
 assert.equal(d.saldoPosterior,'0.00')
 assert.equal(d.importe,'0.01')
 assert.equal(d.salidaGtq,'0.02')
 assert.equal(d.deudaCanceladaGtq,'0.03')
 assert.equal(d.diferenciaGtq,'-0.01')
})
