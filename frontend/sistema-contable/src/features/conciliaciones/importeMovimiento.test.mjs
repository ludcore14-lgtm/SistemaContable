import test from 'node:test'
import assert from 'node:assert/strict'
import fs from 'node:fs'
import ts from 'typescript'

const formato = fs.readFileSync(new URL('../inventario/importesValoracion.ts', import.meta.url), 'utf8')
const movimiento = fs.readFileSync(new URL('./importeMovimiento.ts', import.meta.url), 'utf8').replace(/^import .*\r?\n/, '')
const source = ts.transpile(formato + '\n' + movimiento, { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2022 })
const { textoImporteMovimiento } = await import('data:text/javascript;base64,' + Buffer.from(source).toString('base64'))

test('Una fila nueva y un importe borrado se muestran sin romper la pantalla', () => {
  assert.equal(textoImporteMovimiento(''), 'Importe pendiente')
  assert.equal(textoImporteMovimiento(' '), 'Importe pendiente')
})
test('El importe ingresado conserva signo y centavos', () => {
  assert.equal(textoImporteMovimiento('-56.00'), 'Q-56')
  assert.equal(textoImporteMovimiento('0'), 'Q0')
  assert.equal(textoImporteMovimiento('764.14'), 'Q764.14')
})


