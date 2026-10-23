import test from 'node:test'
import assert from 'node:assert/strict'
import { leerCsv, validarFila, claveMovimiento } from './importacion.ts'
test('CSV conserva comas, saltos de línea y comillas dentro de conceptos', () => {
  assert.deepEqual(leerCsv('\uFEFFfecha,referencia,concepto,importe\r\n2026-10-02,abc,"Pago, ""banco""\nsegunda línea",-56.00'), [['fecha','referencia','concepto','importe'],['2026-10-02','abc','Pago, "banco"\nsegunda línea','-56.00']])
  assert.throws(() => leerCsv('a,b\n"sin cerrar'), /comillas/)
})
test('CSV con punto y coma y decimal con coma', () => {
  const filas = leerCsv('fecha;ref;concepto;importe\n02/10/2026;123;Pago;-56,00')
  assert.equal(validarFila(filas[1], [0,1,2,3], '2026-10-01', '2026-10-02').importe, '-56.00')
})
test('Valida fecha real, rango y límites de importe sin redondear', () => {
  const f = (fecha, importe) => validarFila([fecha,'123','Pago',importe], [0,1,2,3], '2026-02-01', '2026-10-02')
  assert.throws(() => f('2026-02-30','1'), /Fecha inválida/)
  assert.throws(() => f('2026-10-03','1'), /fuera/)
  for (const importe of ['0','1.234','1,000.00','=1+2','NaN']) assert.throws(() => f('2026-10-02',importe))
  assert.equal(f('2026-10-02','-0.01').importe, '-0.01')
  assert.equal(f('2026-10-02','9999999999999999.99').importe, '9999999999999999.99')
})
test('Selecciona columnas del banco y reconoce posibles duplicados', () => {
  const a = validarFila(['-56','Pago','02/10/2026','123'], [2,3,1,0], '2026-10-02','2026-10-02')
  const b = validarFila(['2026-10-02','123','pago','-56.00'], [0,1,2,3], '2026-10-02','2026-10-02')
  assert.equal(claveMovimiento(a), claveMovimiento(b))
  assert.equal(claveMovimiento(a), claveMovimiento({ ...b, importe: '-56' }))
})
