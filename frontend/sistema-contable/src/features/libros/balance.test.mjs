import test from 'node:test'
import assert from 'node:assert/strict'
import { balanceComprobacion } from './balance.ts'
import { mayor } from './calculos.ts'
const filtro = { empresaId:'e', desde:'2026-10-01', hasta:'2026-10-02' }
const asiento = (fecha, extra = {}) => ({ id:fecha, empresaId:'e', fecha, numero:1, anulado:false, detalles:[{ id:'d1', linea:1, cuentaContableId:'banco', debe:'100.01', haber:'0' },{ id:'d2', linea:2, cuentaContableId:'proveedor', debe:'0', haber:'100.01' }], ...extra })
test('Balance concilia por cuenta con Mayor y excluye otra empresa, anulados y fechas futuras', () => {
  const rows = [asiento('2026-09-30'),asiento('2026-10-01'),asiento('2026-10-02'),asiento('2026-10-03'),asiento('2026-10-01',{empresaId:'otra'}),asiento('2026-10-01',{anulado:true})]
  const b = balanceComprobacion(rows,filtro)
  for (const c of b.filas) { const m = mayor(rows,filtro,c.cuentaId); assert.equal(c.inicial,m.inicial); assert.equal(c.debe,m.debe); assert.equal(c.haber,m.haber); assert.equal(c.final,m.final) }
  assert.equal(b.totales.debe,20002n); assert.equal(b.totales.finalDeudor,30003n); assert.equal(b.totales.finalAcreedor,30003n)
})
test('Conserva saldo sin movimientos y hace visible un descuadre', () => {
  const b = balanceComprobacion([asiento('2026-09-30',{detalles:[{cuentaContableId:'inactiva',debe:'9999999999999999.99',haber:'0'}]})], filtro)
  assert.equal(b.filas.length,1); assert.equal(b.filas[0].final,999999999999999999n); assert.equal(b.totales.debe,0n); assert.equal(b.totales.finalAcreedor,0n)
  assert.throws(()=>balanceComprobacion([], {...filtro,desde:'2026-02-30'}))
})
