import test from 'node:test';
import assert from 'node:assert/strict';
import http from 'node:http';
import {crearPuerta} from './ApiPublica.mjs';
test('Solo permite rutas API y aplica sesión y CORS antes del servidor privado', async () => {
  const vistas=[];
  const api=http.createServer((req,res)=>{vistas.push({url:req.url,origin:req.headers.origin,auth:req.headers.authorization});res.writeHead(200,{'Content-Type':'application/json'});res.end('{"ok":true}');});
  await new Promise(r=>api.listen(0,'127.0.0.1',r));
  const puerta=crearPuerta({puertoApi:api.address().port});
  await new Promise(r=>puerta.listen(0,'127.0.0.1',r));
  const base=`http://127.0.0.1:${puerta.address().port}`;
  try {
    assert.equal((await fetch(base+'/appsettings.json')).status,404);
    assert.equal((await fetch(base+'/api/empresas')).status,401);
    assert.equal((await fetch(base+'/api/auth/empresas',{headers:{Origin:'https://otro.example'}})).status,403);
    assert.equal(vistas.length,0);
    const pre=await fetch(base+'/api/auth/login',{method:'OPTIONS',headers:{Origin:'https://kensei.gt.tc','Access-Control-Request-Method':'POST'}});
    assert.equal(pre.status,204); assert.equal(pre.headers.get('access-control-allow-origin'),'https://kensei.gt.tc');
    const empresas=await fetch(base+'/api/auth/empresas',{headers:{Origin:'https://kensei.gt.tc'}});
    assert.equal(empresas.status,200); assert.equal(empresas.headers.get('access-control-allow-origin'),'https://kensei.gt.tc');
    assert.equal(vistas[0].origin,undefined);
    assert.equal((await fetch(base+'/api/empresas',{headers:{Authorization:'Bearer prueba'}})).status,200);
    assert.equal(vistas[1].auth,'Bearer prueba');
    for(let i=0;i<10;i++) assert.equal((await fetch(base+'/api/auth/login',{method:'POST',body:'{}'})).status,200);
    assert.equal((await fetch(base+'/api/auth/login',{method:'POST',body:'{}'})).status,429);
    const institucion=await fetch(base+'/api/auth/institucion/OPTICA-CENTRAL',{headers:{Origin:'https://kensei.gt.tc'}});
    assert.equal(institucion.status,200); assert.equal(institucion.headers.get('access-control-allow-origin'),'https://kensei.gt.tc');
    assert.equal(vistas.at(-1).url,'/api/auth/institucion/OPTICA-CENTRAL');
    assert.equal(vistas.at(-1).origin,undefined); assert.equal(vistas.at(-1).auth,undefined);
    assert.equal((await fetch(base+'/api/auth/institucion/OPTICA-CENTRAL',{method:'POST',body:'{}'})).status,401);
    for(let i=1;i<60;i++) assert.equal((await fetch(base+'/api/auth/institucion/PRUEBA-'+i)).status,200);
    assert.equal((await fetch(base+'/api/auth/institucion/LIMITE-EXCEDIDO')).status,429);
  } finally {await Promise.all([new Promise(r=>puerta.close(r)),new Promise(r=>api.close(r))]);}
});
