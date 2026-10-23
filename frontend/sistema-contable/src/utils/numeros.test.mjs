import test from 'node:test'
import assert from 'node:assert/strict'
import { sinCerosDecimales } from './numeros.ts'
import { importe } from '../features/asientos/importes.ts'
import { textoValor } from '../features/inventario/importesValoracion.ts'
test('Enteros y fracciones se muestran sin ceros finales',()=>{
 for(const [v,esperado] of [['5.0000','5'],['5.2500','5.25'],['0.0000','0'],['-12.0000','-12'],['-0.0000','0'],['0.00000001','0.00000001'],['1,234.5000','1,234.5']]) assert.equal(sinCerosDecimales(v),esperado)
 assert.equal(sinCerosDecimales(25),'25')
 assert.equal(sinCerosDecimales(null),'')
 assert.equal(sinCerosDecimales('Pendiente'),'Pendiente')
})
test('Los valores grandes conservan todos sus dígitos y los centavos exactos',()=>{
 assert.equal(sinCerosDecimales('999999999999999999.1234567800'),'999999999999999999.12345678')
 assert.equal(importe(1000000000000000000n),'10,000,000,000,000,000')
 assert.equal(importe(125n),'1.25')
 assert.equal(importe(10n),'0.1')
 assert.equal(textoValor('25.0000'),'25')
 assert.equal(textoValor('25.5000'),'25.5')
 assert.equal(textoValor('-0.00001',4),'0')
})
