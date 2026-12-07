import test from 'node:test';
import assert from 'node:assert/strict';
import worker from './index.mjs';

const env = { ALLOWED_ORIGIN: 'https://kensei.gt.tc', DIRECTORY_JSON: JSON.stringify([
  { codigo: 'NACON', codigoAcceso: 'NACON', id: '3a322434-1e06-49cc-9597-b616df37ba71', nombre: 'NACON', apiUrl: 'https://api-nacon.example.com' },
]) };

test('el lookup devuelve la API directa y permite origen Kensei', async () => {
  const response = await worker.fetch(new Request('https://directory.workers.dev/api/auth/institucion/NACON', { headers: { Origin: env.ALLOWED_ORIGIN } }), env);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get('access-control-allow-origin'), env.ALLOWED_ORIGIN);
  assert.equal(response.headers.get('cache-control'), 'public, max-age=300');
  assert.deepEqual(await response.json(), { id: '3a322434-1e06-49cc-9597-b616df37ba71', codigo: 'NACON', codigoAcceso: 'NACON', nombre: 'NACON', apiUrl: 'https://api-nacon.example.com' });
});

test('no proxya rutas operativas y no acepta otros orígenes', async () => {
  const operaciones = await worker.fetch(new Request('https://directory.workers.dev/api/empresas'), env);
  assert.equal(operaciones.status, 404);
  const externo = await worker.fetch(new Request('https://directory.workers.dev/api/auth/institucion/NACON', { headers: { Origin: 'https://otro.example' } }), env);
  assert.equal(externo.status, 403);
});

test('rechaza endpoints que no usen HTTPS en la configuración', async () => {
  const response = await worker.fetch(new Request('https://directory.workers.dev/api/auth/institucion/NACON'), { ...env, DIRECTORY_JSON: JSON.stringify([{ ...JSON.parse(env.DIRECTORY_JSON)[0], apiUrl: 'http://192.168.0.32:5036' }]) });
  assert.equal(response.status, 503);
});
