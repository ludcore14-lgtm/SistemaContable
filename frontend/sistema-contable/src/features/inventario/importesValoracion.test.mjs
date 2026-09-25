import { test } from 'node:test'
import assert from 'node:assert/strict'
import { parseValoracion, textoValor } from './importesValoracion.ts'
test('Conserva importes de ocho decimales y magnitudes grandes sin redondeo binario', () => {
  const data = parseValoracion('{"valorTotal":999999999999999999.12345678,"costoPromedio":0.00000001,"cantidad":7,"total":1}')
  assert.equal(data.valorTotal, '999999999999999999.12345678')
  assert.equal(data.cantidad, 7)
  assert.equal(data.total, 1)
  assert.equal(textoValor(data.valorTotal, 8), '999,999,999,999,999,999.12345678')
  assert.equal(textoValor(data.costoPromedio, 8), '0.00000001')
})
test('Conserva texto libre y costos pendientes', () => {
  const motivo = 'Referencia "costoDocumento":123'
  assert.equal(parseValoracion(JSON.stringify({ motivo })).motivo, motivo)
  assert.equal(parseValoracion('{"costoPromedio":null}').costoPromedio, null)
  assert.equal(textoValor('78.00000000'), '78.00')
})

test('Costos se presentan con hasta cuatro decimales y redondeo decimal exacto', () => {
  assert.equal(textoValor('7.63682'), '7.6368')
  assert.equal(textoValor('9.99995'), '10.00')
  assert.equal(textoValor('123456789123456789.12345'), '123,456,789,123,456,789.1235')
  assert.equal(textoValor('7.63682', 6), '7.63682')
})

test('Correcciones conservan valores exactos y diferencias negativas para confirmar la vista previa', () => {
  const data = parseValoracion('{"valorAnterior":999999999999999999.12345678,"valorNuevo":999999999999999998.12345678,"diferencia":-1.00000000,"costoNuevo":100.1234,"promedioNuevo":50.0617}')
  assert.equal(data.valorAnterior, '999999999999999999.12345678')
  assert.equal(data.diferencia, '-1.00000000')
  assert.equal(textoValor(data.diferencia, 8), '-1.00')
  assert.equal(data.costoNuevo, '100.1234')
  assert.equal(data.promedioNuevo, '50.0617')
})
