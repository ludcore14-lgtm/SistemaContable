import test from 'node:test'
import assert from 'node:assert/strict'
import { cantidadesIniciales, enviarEntrega, cantidadExacta, textoCantidad } from './cantidadesEntrega.ts'
const l = (lineaOrden, pendiente = '2', existencia = '3') => ({ lineaOrden, articuloId: 'a', pendiente, existencia, activo: true, permiteDecimales: true })
const p = lineas => ({ ordenId: 'o', bodegaId: 'b', versionOrden: 'v', solicitudId: 's', observaciones: 'Texto "cantidad":123', lineas })
test('Toma todo el pendiente de la orden incluso cuando falta existencia', () => {
 assert.deepEqual(cantidadesIniciales([l(0), l(1)]), { 0: '2.0000', 1: '2.0000' })
 assert.equal(cantidadesIniciales([{ ...l(0), activo: false }])[0], '2.0000')
 assert.equal(cantidadesIniciales([{ ...l(0, '2', '1.5'), permiteDecimales: false }])[0], '2.0000')
})
test('Valida pendiente, saldo agregado, unidad y cantidades incompletas antes de registrar', () => {
 for (const lineas of [[{ ...l(0), entregar: '3' }], [{ ...l(0), entregar: '2' }, { ...l(1), entregar: '2' }], [{ ...l(0), entregar: '' }], [{ ...l(0), entregar: '0' }], [{ ...l(0), entregar: '-1' }], [{ ...l(0), entregar: '0.00001' }], [{ ...l(0), permiteDecimales: false, entregar: '1.5' }]]) assert.throws(() => enviarEntrega(p(lineas)))
})
test('Conserva cuatro decimales y textos libres al serializar', () => {
 const body = enviarEntrega(p([{ ...l(0, '999999998.9999', '999999999.0000'), entregar: '999999998.9999' }, { ...l(1, '0'), entregar: '0' }]))
 assert.ok(body.includes('"cantidad":999999998.9999'))
 assert.equal(JSON.parse(body).observaciones, 'Texto "cantidad":123')
 assert.equal(JSON.parse(body).lineas.length, 1)
 assert.equal(textoCantidad(cantidadExacta('0.0001')), '0.0001')
})
