import { test } from 'node:test'
import assert from 'node:assert/strict'
import { validarCatalogo } from './validar.ts'
const form = { codigo: 'PROD-001', nombre: 'Tornillo', unidadMedidaId: 'u', bodegaPredeterminadaId: 'b', tipoProducto: 'Venta' }
const bodegas = [{ id: 'b', tipo: 'bodegas', activo: true }]
const unidades = [{ id: 'u', tipo: 'unidades', activo: true }]
test('Producto exige unidad activa y nombre/código válidos', () => {
  assert.equal(validarCatalogo(form, 'productos', unidades, bodegas), null)
  assert.ok(validarCatalogo(form, 'productos', [], bodegas))
  assert.ok(validarCatalogo(form, 'productos', [{ ...unidades[0], activo: false }], bodegas))
  for (const codigo of ['A B', '<script>', 'X'.repeat(31)]) assert.ok(validarCatalogo({ ...form, codigo }, 'productos', unidades, bodegas))
  for (const nombre of [' ', 'a'.repeat(201)]) assert.ok(validarCatalogo({ ...form, nombre }, 'productos', unidades, bodegas))
})
test('Unidades y bodegas se crean antes de tener productos', () => {
  for (const tipo of ['unidades', 'bodegas']) assert.equal(validarCatalogo({ ...form, unidadMedidaId: '' }, tipo, [], []), null)
})
test('Producto exige bodega activa y clasificación conocida, sin valores supuestos', () => {
  assert.match(validarCatalogo({ ...form, bodegaPredeterminadaId: '' }, 'productos', unidades, bodegas), /bodega/)
  assert.match(validarCatalogo(form, 'productos', unidades, [{ ...bodegas[0], activo: false }]), /bodega/)
  assert.match(validarCatalogo(form, 'productos', unidades, []), /bodega/)
  assert.match(validarCatalogo(form, 'productos', unidades, [{ ...bodegas[0], tipo: 'unidades' }]), /bodega/)
  for (const tipoProducto of ['', 'Desconocido']) assert.match(validarCatalogo({ ...form, tipoProducto }, 'productos', unidades, bodegas), /tipo de artículo/)
  for (const tipoProducto of ['ActivoFijo', 'Venta', 'Produccion']) assert.equal(validarCatalogo({ ...form, tipoProducto }, 'productos', unidades, bodegas), null)
})

test('Código automático y servicios sin bodega',()=>{assert.equal(validarCatalogo({...form,codigo:''},'productos',unidades,bodegas),null);assert.equal(validarCatalogo({...form,codigo:'',tipoProducto:'Servicio',tipoArticuloId:'t',bodegaPredeterminadaId:''},'productos',unidades,[]),null);assert.ok(validarCatalogo({...form,codigo:''},'unidades',[],[]))})
