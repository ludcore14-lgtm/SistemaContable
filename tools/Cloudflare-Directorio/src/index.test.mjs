import test from 'node:test';
import assert from 'node:assert/strict';
import worker from './index.mjs';

const env = { ALLOWED_ORIGIN: 'https://kensei.gt.tc', DIRECTORY_JSON: JSON.stringify([
  { codigo: 'FERRETERIA-DEMO', codigoAcceso: 'FERRETERIA-DEMO', id: '00000000-0000-4000-8000-000000000002', nombre: 'Ferretería Demo', apiUrl: 'https://api-kensei.example.com' },
]) };

test('el lookup devuelve la API directa y permite origen Kensei', async () => {
  const response = await worker.fetch(new Request('https://directory.workers.dev/api/auth/institucion/FERRETERIA-DEMO', { headers: { Origin: env.ALLOWED_ORIGIN } }), env);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get('access-control-allow-origin'), env.ALLOWED_ORIGIN);
  assert.equal(response.headers.get('cache-control'), 'public, max-age=300');
  assert.deepEqual(await response.json(), { id: '00000000-0000-4000-8000-000000000002', codigo: 'FERRETERIA-DEMO', codigoAcceso: 'FERRETERIA-DEMO', nombre: 'Ferretería Demo', apiUrl: 'https://api-kensei.example.com' });
});

test('no proxya rutas operativas y no acepta otros orígenes', async () => {
  const operaciones = await worker.fetch(new Request('https://directory.workers.dev/api/empresas'), env);
  assert.equal(operaciones.status, 404);
  const externo = await worker.fetch(new Request('https://directory.workers.dev/api/auth/institucion/FERRETERIA-DEMO', { headers: { Origin: 'https://otro.example' } }), env);
  assert.equal(externo.status, 403);
});

test('rechaza endpoints que no usen HTTPS en la configuración', async () => {
  const response = await worker.fetch(new Request('https://directory.workers.dev/api/auth/institucion/FERRETERIA-DEMO'), { ...env, DIRECTORY_JSON: JSON.stringify([{ ...JSON.parse(env.DIRECTORY_JSON)[0], apiUrl: 'http://192.168.0.32:5036' }]) });
  assert.equal(response.status, 503);
});
