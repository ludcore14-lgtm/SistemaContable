import { test } from 'node:test'
import assert from 'node:assert/strict'
import { diario, mayor, validarFechas } from './calculos.ts'

const filtro = { empresaId: 'e', desde: '2026-11-01', hasta: '2026-11-30' }
const asiento = (id, fecha, numero, debe, haber, extra = {}) => ({ id, empresaId: 'e', fecha, numero, concepto: 'Prueba', anulado: false, detalles: [
  { id: `${id}-1`, linea: 1, cuentaContableId: 'caja', debe, haber: '0' },
  { id: `${id}-2`, linea: 2, cuentaContableId: 'proveedores', debe: '0', haber },
], ...extra })
test('Diario cronológico, extremos inclusivos, aislamiento de empresa y anulados', () => {
  const rows = [asiento('b', '2026-11-30', 2, '0.20', '0.20'), asiento('a', '2026-11-01', 1, '0.10', '0.10'),
    asiento('c', '2026-11-15', 3, '100', '100', { anulado: true }), asiento('d', '2026-11-15', 4, '200', '200', { empresaId: 'otra' })]
  const d = diario(rows, filtro)
  assert.deepEqual(d.lineas.map(l => l.numero), [1, 1, 2, 2])
  assert.equal(d.debe, 30n); assert.equal(d.haber, 30n); assert.equal(d.anulados, 1)
  assert.equal(rows[0].id, 'b')
})
test('Mayor conserva saldo anterior, signo acreedor, centavos y cuenta sin movimientos', () => {
  const rows = [asiento('previo', '2025-12-31', 1, '100.01', '100.01'), asiento('a', '2026-11-01', 2, '0.10', '0.10'),
    asiento('anulado', '2026-10-31', 3, '800', '800', { anulado: true }), asiento('futuro', '2026-12-01', 4, '600', '600')]
  const m = mayor(rows, filtro, 'proveedores')
  assert.equal(m.inicial, -10001n); assert.equal(m.final, -10011n); assert.equal(m.lineas[0].saldo, -10011n)
  assert.equal(mayor(rows, { ...filtro, desde: '2026-10-01', hasta: '2026-10-30' }, 'caja').final, 10001n)
  assert.equal(mayor(rows, filtro, 'inexistente').final, 0n)
})
test('Orden estable por número y línea; sumas grandes exactas', () => {
  const row = asiento('a', '2026-11-01', 2, '9999999999999999.99', '9999999999999999.99')
  row.detalles.reverse()
  const d = diario([row, asiento('b', '2026-11-01', 1, '0.01', '0.01')], filtro)
  assert.equal(d.debe, 1000000000000000000n)
  assert.deepEqual(d.lineas.map(l => l.linea), [1, 2, 1, 2])
})
test('Rechaza fechas incompletas, inexistentes y rangos invertidos', () => {
  for (const [desde, hasta] of [['', '2026-11-30'], ['2026-02-30', '2026-11-30'], ['2026-12-01', '2026-11-30']]) {
    assert.ok(validarFechas(desde, hasta)); assert.throws(() => diario([], { ...filtro, desde, hasta }))
  }
  assert.equal(validarFechas('2024-02-29', '2024-02-29'), null)
})
