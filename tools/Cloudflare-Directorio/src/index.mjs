const CODIGO = /^[A-Z0-9](?:[A-Z0-9-]{0,62}[A-Z0-9])$/;
const ID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function leerDirectorio(texto) {
  let filas;
  try { filas = JSON.parse(texto ?? '[]'); } catch { throw new Error('DIRECTORY_JSON no es JSON válido.'); }
  if (!Array.isArray(filas)) throw new Error('DIRECTORY_JSON debe ser una lista.');
  const codigos = new Set();
  return filas.map(fila => {
    const codigo = String(fila.codigo ?? '').trim().toUpperCase();
    const codigoAcceso = String(fila.codigoAcceso ?? codigo).trim().toUpperCase();
    const id = String(fila.id ?? '').trim();
    const nombre = String(fila.nombre ?? '').trim();
    const apiUrl = new URL(String(fila.apiUrl ?? ''));
    if (!CODIGO.test(codigo) || !CODIGO.test(codigoAcceso) || !ID.test(id) || !nombre || nombre.length > 200 ||
        apiUrl.protocol !== 'https:' || apiUrl.username || apiUrl.password || apiUrl.search || apiUrl.hash || codigos.has(codigo)) {
      throw new Error('DIRECTORY_JSON contiene una empresa inválida o repetida.');
    }
    codigos.add(codigo);
    return { id, codigo, codigoAcceso, nombre, apiUrl: apiUrl.href.replace(/\/$/, '') };
  });
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const origen = request.headers.get('Origin');
    const permitido = env.ALLOWED_ORIGIN ?? 'https://kensei.gt.tc';
    const headers = new Headers({
      'Content-Type': 'application/json; charset=utf-8',
      'X-Content-Type-Options': 'nosniff',
      'Cache-Control': 'public, max-age=300',
      'Vary': 'Origin',
    });
    if (origen && origen !== permitido) return new Response(JSON.stringify({ message: 'Origen no permitido.' }), { status: 403, headers });
    if (origen === permitido) {
      headers.set('Access-Control-Allow-Origin', permitido);
      headers.set('Access-Control-Allow-Methods', 'GET, HEAD, OPTIONS');
      headers.set('Access-Control-Allow-Headers', request.headers.get('Access-Control-Request-Headers') ?? 'Content-Type');
      headers.set('Access-Control-Max-Age', '600');
    }
    if (request.method === 'OPTIONS') return new Response(null, { status: origen === permitido ? 204 : 403, headers });
    if (!['GET', 'HEAD'].includes(request.method)) return new Response(JSON.stringify({ message: 'Método no permitido.' }), { status: 405, headers });
    const match = url.pathname.match(/^\/api\/auth\/institucion\/([A-Za-z0-9-]{2,64})$/);
    if (!match) return new Response(JSON.stringify({ message: 'No encontrado.' }), { status: 404, headers });
    let empresas;
    try { empresas = leerDirectorio(env.DIRECTORY_JSON); }
    catch { return new Response(JSON.stringify({ message: 'El directorio de empresas no está configurado correctamente.' }), { status: 503, headers }); }
    const codigo = match[1].toUpperCase();
    const empresa = empresas.find(x => x.codigo === codigo);
    if (!empresa) return new Response(JSON.stringify({ message: 'No se encontró una empresa disponible con ese identificador.' }), { status: 404, headers });
    const cuerpo = JSON.stringify(empresa);
    return new Response(request.method === 'HEAD' ? null : cuerpo, { status: 200, headers });
  },
};

export { leerDirectorio };
