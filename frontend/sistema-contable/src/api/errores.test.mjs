import { test } from 'node:test'
import assert from 'node:assert/strict'
import { mensajeApi } from './errores.ts'

test('Conserva mensajes del backend y traduce errores genéricos', () => {
  assert.equal(mensajeApi({ errors: { Numero: ['El número ya existe.'] } }, 400), 'El número ya existe.')
  assert.equal(mensajeApi({ detail: 'El período está cerrado.' }, 409), 'El período está cerrado.')
  assert.equal(mensajeApi({ message: 'Cuenta inactiva.' }, 400), 'Cuenta inactiva.')
  assert.equal(mensajeApi('El asiento ya existe.', 409), 'El asiento ya existe.')
  assert.match(mensajeApi({ title: 'Internal Server Error' }, 500), /servidor/)
  assert.match(mensajeApi('<html>Error</html>', 502), /servidor/)
})
