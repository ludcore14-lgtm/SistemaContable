import http from 'node:http';
export function crearPuerta({ puertoApi = 5036, origen = 'https://kensei.gt.tc' } = {}) {
  const intentos = new Map();
  return http.createServer((req, res) => {
    res.setHeader('Cache-Control', 'no-store');
    res.setHeader('X-Content-Type-Options', 'nosniff');
    const responder = (status, message) => { res.writeHead(status, {'Content-Type':'application/json'}); res.end(JSON.stringify({message})); };
    if (req.headers.origin && req.headers.origin !== origen) return responder(403, 'Origen no permitido.');
    if (req.headers.origin === origen) {
      res.setHeader('Access-Control-Allow-Origin', origen);
      res.setHeader('Vary', 'Origin');
      res.setHeader('Access-Control-Expose-Headers', 'Content-Disposition');
    }
    let ruta;
    try { ruta = new URL(req.url, 'http://localhost'); } catch { return responder(400,'Solicitud no válida.'); }
    if (!ruta.pathname.startsWith('/api/') || /%2f|%5c|%2e/i.test(ruta.pathname) || ruta.pathname.includes('\\')) return responder(404,'No encontrado.');
    if (!['GET','HEAD','POST','PUT','PATCH','DELETE','OPTIONS'].includes(req.method)) return responder(405,'Método no permitido.');
    if (req.method === 'OPTIONS') {
      if (req.headers.origin !== origen) return responder(403,'Origen no permitido.');
      res.writeHead(204, {'Access-Control-Allow-Methods':'GET, HEAD, POST, PUT, PATCH, DELETE, OPTIONS','Access-Control-Allow-Headers':'Authorization, Content-Type, ngrok-skip-browser-warning','Access-Control-Max-Age':'600'}); res.end(); return;
    }
    const anonimo = ((ruta.pathname === '/api/auth/empresas' || /^\/api\/auth\/institucion\/[A-Za-z0-9-]{2,64}$/.test(ruta.pathname)) && ['GET','HEAD'].includes(req.method)) || (ruta.pathname === '/api/auth/login' && req.method === 'POST');
    if (!anonimo && !/^Bearer\s+\S+$/i.test(req.headers.authorization ?? '')) return responder(401,'Se requiere iniciar sesión.');
    if (ruta.pathname === '/api/auth/login' || ruta.pathname.startsWith('/api/auth/institucion/')) {
      const ahora = Date.now();
      for (const [clave, valor] of intentos) if (valor.hasta < ahora) intentos.delete(clave);
      const ip = String(req.headers['x-forwarded-for'] ?? req.socket.remoteAddress).split(',')[0].trim();
      const claveIntento = ip + (ruta.pathname === '/api/auth/login' ? ':login' : ':institucion');
      const estado = intentos.get(claveIntento) ?? {n:0,hasta:ahora+60000};
      if (++estado.n > (ruta.pathname === '/api/auth/login' ? 10 : 60) || intentos.size > 10000) { res.setHeader('Retry-After','60'); return responder(429,'Demasiados intentos. Espera un minuto.'); }
      intentos.set(claveIntento, estado);
    }
    if (Number(req.headers['content-length'] ?? 0) > 20000000) return responder(413,'Archivo demasiado grande.');
    const headers = {...req.headers, host:`127.0.0.1:${puertoApi}`};
    for (const nombre of ['connection','origin','x-forwarded-host','x-forwarded-proto','ngrok-skip-browser-warning']) delete headers[nombre];
    const upstream = http.request({hostname:'127.0.0.1',port:puertoApi,path:ruta.pathname+ruta.search,method:req.method,headers}, respuesta => {
      const salida = {...respuesta.headers,'cache-control':'no-store'};
      delete salida['access-control-allow-origin']; delete salida['access-control-allow-credentials'];
      res.writeHead(respuesta.statusCode, salida); respuesta.pipe(res);
    });
    upstream.setTimeout(60000, () => upstream.destroy());
    upstream.on('error', () => { if (!res.headersSent) responder(502,'El servidor de Kensei no está disponible.'); else res.destroy(); });
    req.on('aborted', () => upstream.destroy());
    let bytes=0;
    req.on('data', chunk => { bytes+=chunk.length; if(bytes>20000000) { upstream.destroy(); if(!res.headersSent) responder(413,'Archivo demasiado grande.'); } });
    req.pipe(upstream);
  });
}
if (process.argv[1]?.endsWith('api-publica.mjs')) crearPuerta().listen(15037,'127.0.0.1',()=>console.log('Puerta API disponible solo en 127.0.0.1:15037'));
