import test from 'node:test'
import assert from 'node:assert/strict'
import {rangoImc,edadEnFecha} from './imc.ts'
test('Clasificación respeta límites inclusivos y excluyentes CDC',()=>{
 for(const [v,n] of [[18.499,'Bajo peso'],[18.5,'Peso saludable'],[24.999,'Peso saludable'],[25,'Sobrepeso'],[29.999,'Sobrepeso'],[30,'Obesidad clase I'],[34.999,'Obesidad clase I'],[35,'Obesidad clase II'],[37.78,'Obesidad clase II'],[39.999,'Obesidad clase II'],[40,'Obesidad clase III']])assert.equal(rangoImc(v)?.nombre,n)
 assert.equal(rangoImc(NaN),null);assert.equal(rangoImc(0),null)
})
test('Edad de referencia corresponde al día de consulta y requiere nacimiento',()=>{
 assert.equal(edadEnFecha('2006-10-14','2026-10-13'),19)
 assert.equal(edadEnFecha('2006-10-14','2026-10-14'),20)
 assert.equal(edadEnFecha(null,'2026-10-13'),null)
 assert.equal(edadEnFecha('2027-01-01','2026-10-13'),null)
})
