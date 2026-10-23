import test from 'node:test'
import assert from 'node:assert/strict'
import { calcularLinea, calcularVenta, dinero, enviarVenta, leerVentas } from './importesVenta.ts'
const linea = (cambio = {}) => ({ articuloId: 'producto', cantidad: '2', precio: '112.00', descuento: '0', iva: 12, motivoSinIva: '', ...cambio })
test('IVA incluido se separa sin sumarse dos veces y descuenta sobre precio final', () => {
 assert.deepEqual(calcularLinea(linea()), { total: 22400n, base: 20000n, impuesto: 2400n })
 assert.deepEqual(calcularLinea(linea({ descuento: '10' })), { total: 20160n, base: 18000n, impuesto: 2160n })
 assert.deepEqual(calcularLinea(linea({ iva: 0, motivoSinIva: 'Exento' })), { total: 22400n, base: 22400n, impuesto: 0n })
})
test('Redondeo por línea y sumas conservan todos los centavos', () => {
 const l = linea({ cantidad: '0.5', precio: '0.01' })
 assert.equal(calcularLinea(l).total, 1n)
 assert.equal(calcularVenta([l, l]).total, 2n)
 const total = calcularVenta([linea({ cantidad: '999999', precio: '9999999999.99' })])
 assert.equal(dinero(total.total), '9999989999990000.01')
 assert.equal(total.base + total.impuesto, total.total)
})
test('Valida cantidades, descuentos, moneda numérica y motivo sin IVA', () => {
 for (const cambio of [{ cantidad: '0' }, { cantidad: '1.00001' }, { precio: '-1' }, { precio: '1.001' }, { descuento: '101' }, { descuento: '1.001' }, { iva: 0 }, { iva: 15 }]) assert.throws(() => calcularLinea(linea(cambio)))
 assert.throws(() => calcularVenta([]))
 assert.throws(() => calcularVenta(Array.from({ length: 101 }, () => linea())))
 assert.throws(() => calcularVenta([linea({ cantidad: '999999999', precio: '9999999999.99' })]))
})
test('Lectura y envío JSON no pierden precisión ni alteran observaciones', () => {
 const texto = '{"total":9999999999999999.99,"observaciones":"total: 1.00 y \\"precio\\": \\"1.00\\"","datos":{"base":100.00,"impuesto":12.00}}'
 const leido = leerVentas(texto)
 assert.equal(leido.total, '9999999999999999.99')
 assert.equal(leido.observaciones, 'total: 1.00 y "precio": "1.00"')
 const enviado = enviarVenta({ observaciones: leido.observaciones, lineas: [linea({ cantidad: '0002', precio: '112.00' })] })
 assert.ok(enviado.includes('"cantidad":2'))
 assert.ok(enviado.includes('"precio":112.00'))
 assert.equal(JSON.parse(enviado).observaciones, leido.observaciones)
})
