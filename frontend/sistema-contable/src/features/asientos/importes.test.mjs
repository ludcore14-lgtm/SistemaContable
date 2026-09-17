import { test } from 'node:test'
import assert from 'node:assert/strict'
import { parseAsientos, centavos, importe, totales } from './importes.ts'

test('Conserva el máximo decimal SQL y centavos sin pérdida al leer JSON', () => {
  const data = parseAsientos('{"debe":9999999999999999.99,"haber":0.00,"numero":42}')
  assert.equal(data.debe, '9999999999999999.99')
  assert.equal(data.numero, 42)
  assert.equal(centavos(data.debe), 999999999999999999n)
})
test('No modifica texto que contiene nombres de campos ni comillas', () => {
  const concepto = 'Texto "debe":123 y "haber":4.56'
  assert.equal(parseAsientos(JSON.stringify({ concepto })).concepto, concepto)
})
test('Suma centavos exactos y totales que exceden un importe individual', () => {
  assert.deepEqual(totales([{ debe: '0.10', haber: '0.30' }, { debe: '0.20', haber: '0' }]), { debe: 30n, haber: 30n })
  assert.equal(totales([{ debe: '9999999999999999.99', haber: '0' }, { debe: '0.01', haber: '0' }]).debe, 1000000000000000000n)
  assert.equal(centavos('1.2300'), 123n)
  assert.equal(importe(-1n), '-0.01')
})
test('Rechaza importes fuera del formato esperado en lugar de redondear', () => {
  for (const value of ['0.001', '-1', 'NaN']) assert.throws(() => centavos(value))
})
