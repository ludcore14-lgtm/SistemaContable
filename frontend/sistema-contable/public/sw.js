/* Solo guarda recursos públicos. Nunca guarda la sesión ni respuestas de la API. */
const CACHE = 'nexora-public-v2';
const PUBLIC = ['/offline.html', '/manifest.webmanifest', '/icons/kensei.png'];
self.addEventListener('install', event => event.waitUntil(caches.open(CACHE).then(cache => cache.addAll(PUBLIC))));
self.addEventListener('activate', event => event.waitUntil(caches.keys().then(keys => Promise.all(keys.filter(key => key.startsWith('nexora-public-') && key !== CACHE).map(key => caches.delete(key)))).then(() => self.clients.claim())));
self.addEventListener('message', event => { if (event.data === 'ACTUALIZAR') self.skipWaiting(); });
self.addEventListener('fetch', event => {
 const request = event.request, url = new URL(request.url);
 if (request.method !== 'GET' || url.origin !== self.location.origin || request.headers.has('Authorization') || url.pathname.startsWith('/api/')) return;
 if (request.mode === 'navigate') { event.respondWith(fetch(request).catch(() => caches.open(CACHE).then(cache => cache.match('/offline.html')))); return; }
 if (PUBLIC.includes(url.pathname) && !url.search) event.respondWith(caches.open(CACHE).then(async cache => (await cache.match(url.pathname)) || fetch(request)));
});
