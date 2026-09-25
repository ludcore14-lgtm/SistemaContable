import { test } from 'node:test'
import assert from 'node:assert/strict'
import { leerImporte, validar, serializar, cuentasMovimiento } from './crear.ts'
import { parseAsientos } from './importes.ts'
const periodos = [{ id: 'p', fechaInicio: '2026-11-01', fechaFin: '2026-11-30', cerrado: false }]
const cuentas = [{ id: 'a', activa: true, cuentaPadreId: null }, { id: 'b', activa: true, cuentaPadreId: null }]
const form = () => ({ periodoContableId: 'p', fecha: '2026-11-15', numero: '5', concepto: 'Compra', tipoDocumento: '', documentoReferencia: '', createdBy: '', detalles: [{ id: '1', cuentaContableId: 'a', descripcion: '', debe: '10.25', haber: '' }, { id: '2', cuentaContableId: 'b', descripcion: '', debe: '', haber: '10,25' }] })
test('Acepta asiento cuadrado y coma decimal sin perder precisión', () => { assert.equal(validar(form(), periodos, cuentas), null); assert.equal(leerImporte('10,25'), 1025n) })
test('Rechaza decimales excesivos, negativos, miles y desbordamiento', () => { for (const value of ['0.001', '-1', '1,000.00', '10000000000000000', '1e3']) assert.throws(() => leerImporte(value)) })
test('No permite períodos cerrados ni fechas fuera del período', () => {
  assert.match(validar(form(), [{ ...periodos[0], cerrado: true }], cuentas), /abierto/)
  assert.match(validar({ ...form(), fecha: '2026-12-01' }, periodos, cuentas), /fecha/)
})
test('Excluye agrupadoras incluso si su único hijo está inactivo', () => {
  assert.deepEqual(cuentasMovimiento([{ id: 'p', activa: true, cuentaPadreId: null }, { id: 'h', activa: false, cuentaPadreId: 'p' }]), [])
})
test('Rechaza líneas vacías, ambos lados y asiento descuadrado', () => {
  const f = form(); f.detalles[0].debe = ''; assert.match(validar(f, periodos, cuentas), /solo en uno/)
  f.detalles[0].debe = '1'; f.detalles[0].haber = '1'; assert.match(validar(f, periodos, cuentas), /solo en uno/)
  f.detalles[0].haber = ''; assert.match(validar(f, periodos, cuentas), /cuadrado/)
})
test('Valida encabezado y cuentas', () => {
  assert.match(validar({ ...form(), numero: '1.5' }, periodos, cuentas), /entero/)
  assert.match(validar({ ...form(), concepto: ' ' }, periodos, cuentas), /concepto/)
  assert.match(validar(form(), periodos, []), /cuenta activa/)
})
test('Serializa el máximo decimal exacto como número JSON y escapa texto', () => {
  const f = form(); f.concepto = 'Texto "debe":123'; f.detalles[0].debe = '9999999999999999.99'; f.detalles[1].haber = f.detalles[0].debe
  const json = serializar(f); assert.ok(json.includes('"debe":9999999999999999.99'))
  const result = parseAsientos(json); assert.equal(result.detalles[0].debe, f.detalles[0].debe); assert.equal(result.concepto, f.concepto); assert.equal(result.numero, 5)
  assert.equal(result.detalles[0].id, undefined)
})

test('Exige dos líneas y evita pérdida de centavos al sumar', () => {
  const f = form(); f.detalles = [f.detalles[0]]
  assert.match(validar(f, periodos, cuentas), /dos líneas/)
  f.detalles = [{ ...form().detalles[0], debe: '0.10' }, { ...form().detalles[0], id: '3', debe: '0.20' }, { ...form().detalles[1], haber: '0.30' }]
  assert.equal(validar(f, periodos, cuentas), null)
  f.detalles[2].haber = '0.31'
  assert.match(validar(f, periodos, cuentas), /cuadrado/)
})

test('Conversión USD calcula centavos exactos y rechaza descuadre por redondeo', async () => {
  const { conversionGTQ } = await import('./crear.ts')
  const f = { moneda: 'USD', tipoCambio: '7.63682', fuenteTipoCambio: 'Documento', fecha: '2026-09-25', fechaTipoCambio: '2026-09-25', detalles: [{ debe: '100', haber: '' }, { debe: '', haber: '100' }] }
  assert.deepEqual(conversionGTQ(f), { debe: 76368n, haber: 76368n })
  assert.throws(() => conversionGTQ({ ...f, tipoCambio: '7.5', detalles: [{ debe: '0.01', haber: '' }, { debe: '0.01', haber: '' }, { debe: '', haber: '0.02' }] }))
  assert.throws(() => conversionGTQ({ ...f, fechaTipoCambio: '2026-09-24' }))
})
