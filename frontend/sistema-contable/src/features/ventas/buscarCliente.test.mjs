import test from 'node:test'
import assert from 'node:assert/strict'
import { coincideCliente } from './buscarCliente.ts'
const c={codigo:'CLI-000123',nombre:'José Luis Pérez López',primerNombre:'José',segundoNombre:'Luis',primerApellido:'Pérez',segundoApellido:'López',identificacion:'1234567K',tipoIdentificacion:'Pasaporte',numeroIdentificacion:'AB987654'}
test('Busca por código, cada nombre y apellido, NIT y pasaporte sin depender de tildes',()=>{
 for(const q of ['CLI-000123','cli000123','Jose','Luis','Perez','Lopez','Perez Jose','1234567-K','AB-987654','pasaporte'])assert.equal(coincideCliente(c,q),true,q)
 assert.equal(coincideCliente(c,'Otra persona'),false)
 assert.equal(coincideCliente(c,''),true)
})
test('Busca clientes anteriores y DPI con separadores sin requerir nuevos campos',()=>{
 assert.equal(coincideCliente({codigo:'CLI-1',nombre:'Alejandro Amado',identificacion:'CF'},'amado'),true)
 assert.equal(coincideCliente({...c,tipoIdentificacion:'DPI',numeroIdentificacion:'1234567890101'},'1234-56789-0101'),true)
})
