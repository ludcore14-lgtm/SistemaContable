import test from 'node:test'
import assert from 'node:assert/strict'
import {hora12,hora24} from './horas.ts'
test('Medianoche, mediodía y cambio AM/PM mantienen la hora real',()=>{
 assert.equal(hora12('00:52:00'),'12:52 AM');assert.equal(hora12('12:52:00'),'12:52 PM');assert.equal(hora12('23:30'),'11:30 PM')
 assert.equal(hora24(12,0,'AM'),'00:00');assert.equal(hora24(12,0,'PM'),'12:00');assert.equal(hora24(1,30,'PM'),'13:30')
 for(let h=0;h<24;h++)assert.equal(hora24(h%12||12,45,h<12?'AM':'PM'),`${String(h).padStart(2,'0')}:45`)
})
