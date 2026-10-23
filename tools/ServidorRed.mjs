import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const root=fs.realpathSync(path.resolve(process.env.NEXORA_WEB_ROOT??path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../frontend/sistema-contable/dist-red')));
const host=process.env.NEXORA_RED_HOST??'127.0.0.1',port=Number(process.env.NEXORA_RED_PORT??8080);
const mime={'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.css':'text/css; charset=utf-8','.svg':'image/svg+xml','.png':'image/png','.webp':'image/webp','.ico':'image/x-icon','.mp4':'video/mp4','.webmanifest':'application/manifest+json','.json':'application/json','.woff2':'font/woff2'};
const server=http.createServer((req,res)=>{
 res.setHeader('X-Content-Type-Options','nosniff');res.setHeader('Referrer-Policy','same-origin');
 if(req.url.startsWith('/api/')){
  const headers={...req.headers,host:'127.0.0.1:5036'};delete headers.connection;delete headers['x-forwarded-host'];delete headers['x-forwarded-proto'];
  const upstream=http.request({hostname:'127.0.0.1',port:5036,path:req.url,method:req.method,headers},r=>{res.writeHead(r.statusCode,{...r.headers,'cache-control':'no-store'});r.pipe(res)});
  upstream.setTimeout(60000,()=>upstream.destroy());upstream.on('error',()=>{if(!res.headersSent){res.writeHead(502,{'Content-Type':'application/json'});res.end(JSON.stringify({message:'El servicio del sistema no está disponible. Inicia la API en este equipo.'}))}else res.destroy()});
  req.on('aborted',()=>upstream.destroy());let bytes=0;req.on('data',chunk=>{bytes+=chunk.length;if(bytes>20000000){upstream.destroy();if(!res.headersSent)res.writeHead(413);res.end()}});req.pipe(upstream);return;
 }
 if(!['GET','HEAD'].includes(req.method)){res.writeHead(405);res.end();return}
 let pathname;try{pathname=decodeURIComponent(new URL(req.url,'http://localhost').pathname)}catch{res.writeHead(400);res.end();return}
 let file=path.resolve(root,'.'+pathname);if(file!==root&&!file.startsWith(root+path.sep)){res.writeHead(403);res.end();return}
 if(!fs.existsSync(file)||!fs.statSync(file).isFile()){if(path.extname(pathname)){res.writeHead(404);res.end();return}file=path.join(root,'index.html')}
 const real=fs.realpathSync(file);if(!real.startsWith(root+path.sep)){res.writeHead(403);res.end();return}
 if(file.endsWith('.mp4')){
  const size=fs.statSync(file).size;res.setHeader('Content-Type','video/mp4');res.setHeader('Accept-Ranges','bytes');res.setHeader('Cache-Control','public, max-age=3600');
  const range=req.headers.range;
  if(range){const match=/^bytes=(\d*)-(\d*)$/.exec(range);let start=match&&match[1]?Number(match[1]):0,end=match&&match[2]?Number(match[2]):size-1;if(match&&!match[1]&&match[2]){start=Math.max(0,size-Number(match[2]));end=size-1}if(!match||(!match[1]&&!match[2])||!Number.isSafeInteger(start)||!Number.isSafeInteger(end)||start<0||start>=size||end<start){res.writeHead(416,{'Content-Range':`bytes */${size}`});res.end();return}end=Math.min(end,size-1);res.writeHead(206,{'Content-Range':`bytes ${start}-${end}/${size}`,'Content-Length':end-start+1});if(req.method==='HEAD'){res.end();return}const videoStream=fs.createReadStream(file,{start,end});videoStream.on('error',()=>res.destroy());videoStream.pipe(res);return}
  res.setHeader('Content-Length',size);if(req.method==='HEAD'){res.end();return}const videoStream=fs.createReadStream(file);videoStream.on('error',()=>res.destroy());videoStream.pipe(res);return
 }
 res.setHeader('Content-Type',mime[path.extname(file)]??'application/octet-stream');res.setHeader('Cache-Control',(file.endsWith('index.html')||file.endsWith('sw.js'))?'no-cache':'public, max-age=3600');res.setHeader('Content-Length',fs.statSync(file).size);if(req.method==='HEAD'){res.end();return}const stream=fs.createReadStream(file);stream.on('error',()=>res.destroy());stream.pipe(res);
});server.listen(port,host,()=>console.log(`NEXORA ERP: http://${host}:${port}`));
