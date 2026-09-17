import test from 'node:test'
import assert from 'node:assert/strict'
import { descendientes, filasVisibles } from './tree.ts'

const account = (id, codigo, cuentaPadreId = null, activa = true) => ({ id, codigo, cuentaPadreId, activa, empresaId: 'empresa', nombre: id, tipo: 'Activo' })
const cuentas = [account('raiz', '1'), account('hijo', '1.2', 'raiz'), account('nieto', '1.2.1', 'hijo'), account('otro', '1.10', 'raiz', false)]
test('ordena numéricamente y conserva niveles', () => {
  assert.deepEqual(filasVisibles(cuentas, '', false, new Set()).map(r => [r.cuenta.id, r.depth]), [['raiz', 0], ['hijo', 1], ['nieto', 2], ['otro', 1]])
})
test('buscar revela ancestros incluso si están contraídos', () => {
  assert.deepEqual(filasVisibles(cuentas, 'nieto', false, new Set(['raiz'])).map(r => r.cuenta.id), ['raiz', 'hijo', 'nieto'])
})
test('contraer oculta todos los descendientes', () => {
  assert.deepEqual(filasVisibles(cuentas, '', false, new Set(['raiz'])).map(r => r.cuenta.id), ['raiz'])
})
test('excluye inactivas y conserva padres de coincidencias activas', () => {
  assert.equal(filasVisibles(cuentas, '', true, new Set()).length, 3)
  assert.equal(filasVisibles([account('p', '1', null, false), account('h', '2', 'p')], '', true, new Set()).length, 2)
})
test('descendientes incluye la cuenta para impedir ciclos en el selector', () => {
  assert.deepEqual([...descendientes(cuentas, 'hijo')], ['hijo', 'nieto'])
})
test('cuentas huérfanas y ciclos no se pierden ni bloquean el árbol', () => {
  const malformed = [account('a', '1', 'b'), account('b', '2', 'a'), account('c', '3', 'ausente')]
  assert.equal(filasVisibles(malformed, '', false, new Set()).length, 3)
  assert.equal(descendientes(malformed, 'a').size, 2)
})
