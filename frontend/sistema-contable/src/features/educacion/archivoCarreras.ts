import {leerCsv} from '../conciliaciones/importacion'
export type FilaCatalogo={codigo:string;nombre:string;mensualidad:string}
export type HojaCarreras={nombre:string;filas:string[][]}
export async function abrirArchivoCarreras(archivo:File):Promise<HojaCarreras[]>{
 if(archivo.size>5*1024*1024)throw new Error('El archivo debe pesar como máximo 5 MB.')
 if(/\.csv$/i.test(archivo.name))return [{nombre:archivo.name,filas:leerCsv(await archivo.text())}]
 if(/\.xlsx$/i.test(archivo.name)){
  const {leerExcel}=await import('../conciliaciones/leerExcel')
  const {default:JSZip}=await import('jszip')
  const zip=await JSZip.loadAsync(await archivo.arrayBuffer())
  // La lectura es de valores: ignorar anotaciones y dibujos antiguos evita
  // incompatibilidades de ExcelJS con comentarios de archivos externos.
  for(const ruta of Object.keys(zip.files).filter(n=>/^xl\/worksheets\/_rels\/[^/]+\.rels$/.test(n))){
   const xml=await zip.file(ruta)!.async('string'),doc=new DOMParser().parseFromString(xml,'application/xml')
   for(const nodo of Array.from(doc.getElementsByTagName('Relationship'))){const tipo=nodo.getAttribute('Type')??'';if(tipo.endsWith('/comments')||tipo.endsWith('/vmlDrawing'))nodo.remove()}
   zip.file(ruta,new XMLSerializer().serializeToString(doc))
  }
  return leerExcel(await zip.generateAsync({type:'arraybuffer'}))
 }
 throw new Error('Selecciona un archivo Excel .xlsx o CSV.')
}
export function filasCarreras(hoja:HojaCarreras):FilaCatalogo[]{
 const normalizar=(s:string)=>s.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase().replace(/[^a-z0-9]/g,'')
 const cabecera=hoja.filas[0]?.map(normalizar)??[]
 const buscar=(nombres:string[])=>cabecera.findIndex(c=>nombres.includes(c))
 const nombre=buscar(['carrera','carreras','nombre','nombrecarrera','nombredelacarrera']),precio=buscar(['mensualidad','mensualidadq','costomensual','costomensualq','costomensualgtq','costo','tarifa','tarifamensual','cuota','cuotamensual','preciomensual']),codigo=buscar(['codigo','codigocarrera','codigodelacarrera','codigoopcional'])
 if(nombre<0||precio<0)throw new Error('El archivo necesita las columnas Carrera y Mensualidad (o Costo mensual). Puedes descargar la plantilla.')
 const filas=hoja.filas.slice(1).filter(f=>f.some(v=>v.trim())).map(f=>({codigo:codigo<0?'':(f[codigo]??'').trim(),nombre:(f[nombre]??'').trim(),mensualidad:(f[precio]??'').trim()}))
 if(filas.length===0||filas.length>500)throw new Error('El archivo debe contener entre 1 y 500 carreras.')
 return filas
}
export async function plantillaCarreras(){
 const {default:ExcelJS}=await import('exceljs')
 const libro=new ExcelJS.Workbook(),hoja=libro.addWorksheet('Carreras')
 hoja.columns=[{header:'Carrera',key:'nombre',width:55},{header:'Mensualidad',key:'mensualidad',width:23}]
 hoja.views=[{state:'frozen',ySplit:1}];hoja.autoFilter='A1:B1'
 hoja.getRow(1).font={bold:true,color:{argb:'FFFFFFFF'}};hoja.getRow(1).fill={type:'pattern',pattern:'solid',fgColor:{argb:'FF075575'}}
 hoja.getColumn(2).numFmt='0.00'
 hoja.getCell('A1').note='Nombre de la carrera. Obligatorio, hasta 160 caracteres. Una carrera por fila.'
 hoja.getCell('B1').note='Costo mensual en quetzales, positivo y hasta dos decimales. Escribe valores, sin fórmulas ni separadores de miles.'
 return libro.xlsx.writeBuffer()
}
