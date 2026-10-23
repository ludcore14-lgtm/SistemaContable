import {test} from 'node:test'
import assert from 'node:assert/strict'
import vm from 'node:vm'
import {readFileSync,readdirSync} from 'node:fs'
import path from 'node:path'
import {webcrypto} from 'node:crypto'
import ts from 'typescript'
const source=readFileSync(new URL('./identificadores.ts',import.meta.url),'utf8')
const code=ts.transpileModule(source,{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText
function cargar(crypto){const exports={};vm.runInNewContext(code,{exports,crypto});return exports.nuevoId}
test('Genera UUID v4 con getRandomValues y sin randomUUID en la red HTTP',()=>{const generar=cargar({getRandomValues:a=>webcrypto.getRandomValues(a)});const ids=Array.from({length:10000},generar);assert.equal(new Set(ids).size,ids.length);for(const id of ids)assert.match(id,/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/)})
test('Fija correctamente los bits de versión y variante sin recurrir a Math.random',()=>{assert.equal(cargar({getRandomValues:a=>a.fill(255)})(),'ffffffff-ffff-4fff-bfff-ffffffffffff');assert.equal(cargar({getRandomValues:a=>a.fill(0)})(),'00000000-0000-4000-8000-000000000000')})
test('Ninguna pantalla ni formulario llama directamente a randomUUID',()=>{const root=path.resolve(new URL('..',import.meta.url).pathname.replace(/^\/([A-Za-z]:)/,'$1'));function revisar(dir){for(const entry of readdirSync(dir,{withFileTypes:true})){const p=path.join(dir,entry.name);if(entry.isDirectory())revisar(p);else if(/\.tsx?$/.test(entry.name))assert.doesNotMatch(readFileSync(p,'utf8'),/crypto\.randomUUID\s*(?:\?\.)?\(/,p)}}revisar(root)})
