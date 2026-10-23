import test from 'node:test'
import assert from 'node:assert/strict'
import { parseAnticipo } from './importesAnticipo.ts'
test('Anticipos mantienen centavos máximos en saldos y vista previa', () => {
  const datos = parseAnticipo('{"pendiente":9999999999999999.99,"disponible":9999999999999999.98,"importe":9999999999999999.97,"anticipoConsumidoGtq":9999999999999999.96,"deudaCanceladaGtq":9999999999999999.95,"debe":9999999999999999.94,"haber":0.01,"total":5,"referencia":"pendiente: 12"}')
  assert.equal(datos.pendiente, '9999999999999999.99')
  assert.equal(datos.disponible, '9999999999999999.98')
  assert.equal(datos.importe, '9999999999999999.97')
  assert.equal(datos.anticipoConsumidoGtq, '9999999999999999.96')
  assert.equal(datos.deudaCanceladaGtq, '9999999999999999.95')
  assert.equal(datos.debe, '9999999999999999.94')
  assert.equal(datos.haber, '0.01')
  assert.equal(datos.referencia, 'pendiente: 12')
})
