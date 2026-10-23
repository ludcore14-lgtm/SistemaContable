import test from 'node:test'
import assert from 'node:assert/strict'
import { espacios, inicioSemana, sumarDias } from './horarios.ts'
test('Semana cruza de mes sin depender de la zona horaria', () => { assert.equal(inicioSemana('2026-11-01'), '2026-10-26'); assert.equal(sumarDias('2026-12-31', 1), '2027-01-01') })
test('No ofrece un intervalo que toca una cita por dentro', () => { const h=espacios('2026-10-20','08:00','11:00',30,[{id:'1',fecha:'2026-10-20',hora:'09:00:00',fin:'10:00:00',estado:'Pendiente'}]);assert.equal(h.find(x=>x.hora==='08:45').ocupado,true);assert.equal(h.find(x=>x.hora==='08:30').ocupado,false);assert.equal(h.find(x=>x.hora==='10:00').ocupado,false) })
test('Ignora canceladas y eventos de otro día', () => { const h=espacios('2026-10-20','09:00','10:00',30,[{id:'1',fecha:'2026-10-20',hora:'09:00',fin:'10:00',estado:'Cancelado'},{id:'2',fecha:'2026-10-21',hora:'09:00',fin:'10:00',estado:'Pendiente'}]);assert.ok(h.every(x=>!x.ocupado)) })
test('Reserva toda la duración y no rebasa el rango elegido', () => { const h=espacios('2026-10-20','09:00','10:00',45,[]);assert.deepEqual(h.map(x=>[x.hora,x.fin]),[['09:00','09:45'],['09:15','10:00']]) })
test('Rechaza rangos invertidos y duración inválida', () => { assert.deepEqual(espacios('2026-10-20','12:00','08:00',30,[]),[]);assert.deepEqual(espacios('2026-10-20','08:00','12:00',0,[]),[]) })
