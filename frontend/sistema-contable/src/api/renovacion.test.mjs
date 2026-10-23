import test from 'node:test'
import assert from 'node:assert/strict'
import { debeRenovar } from './renovacion.ts'
test('Renueva cerca del vencimiento solamente durante actividad reciente', () => {
  assert.equal(debeRenovar(600000, 420000, 450000), true)
  assert.equal(debeRenovar(600000, 0, 450000), false)
  assert.equal(debeRenovar(600000, 0, 100000), false)
  assert.equal(debeRenovar(600000, 600000, 600000), false)
})
