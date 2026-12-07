param([switch]$Renovar)
$ErrorActionPreference='Stop'
try {
 Write-Host 'EMISOR PRIVADO DE LICENCIAS KENSEI'
 Write-Host 'Esta herramienta se usa en el equipo del propietario, no se entrega al cliente.'
 Write-Host '1. Empresa de este servidor local'
 Write-Host '2. Empresa de un cliente: introducir su identificador'
 $modo=(Read-Host 'Selecciona 1 o 2').Trim()
 if($modo -eq '1'){
  $empresas=@(Invoke-RestMethod 'http://127.0.0.1:5036/api/auth/empresas' -TimeoutSec 10)
  if(!$empresas.Count){throw 'No hay empresas locales disponibles. Para otro equipo usa la opcion 2.'}
  for($i=0;$i -lt $empresas.Count;$i++){Write-Host (($i+1).ToString()+'. '+$empresas[$i].nombre)}
  $n=[int](Read-Host 'Numero de empresa')
  if($n -lt 1 -or $n -gt $empresas.Count){throw 'Empresa no valida'}
  $empresa=$empresas[$n-1]
 }elseif($modo -eq '2'){
  Write-Host 'En la instalacion del cliente entra como kensei y abre Administracion > Licencia y suscripcion.'
  Write-Host 'Copia Identificador de empresa. El nombre o NIT no sustituyen ese identificador.'
  $idCliente=[guid]::Empty
  if(![guid]::TryParse((Read-Host 'Identificador de empresa del cliente').Trim(),[ref]$idCliente) -or $idCliente -eq [guid]::Empty){throw 'Identificador de empresa no valido'}
  $nombre=(Read-Host 'Nombre de la empresa para tu registro').Trim()
  if(!$nombre -or $nombre.Length -gt 200){throw 'Indica un nombre de empresa de hasta 200 caracteres'}
  $empresa=[pscustomobject]@{id=$idCliente.ToString();nombre=$nombre}
 }else{throw 'Selecciona 1 o 2'}
 $cupo=[int](Read-Host 'Usuarios activos contratados: 10, 15, 25, 50 o 150')
 if($cupo -notin 10,15,25,50,150){throw 'Cupo no valido'}
 $modulos=@('contabilidad','inventarios','compras','ventas','produccion','rh','consultas','educacion')
 for($i=0;$i -lt $modulos.Count;$i++){Write-Host (($i+1).ToString()+'. '+$modulos[$i])}
 $seleccion=@((Read-Host 'Numeros de modulos, separados por coma').Split(',')|ForEach-Object{[int]$_.Trim()}|Select-Object -Unique)
 if(!$seleccion.Count -or @($seleccion|Where-Object{$_ -lt 1 -or $_ -gt $modulos.Count}).Count){throw 'Modulos no validos'}
 $elegidos=@($seleccion|ForEach-Object{$modulos[$_-1]})
 $modalidad=(Read-Host 'Modalidad: mensual o anual').Trim().ToLowerInvariant()
 if($modalidad -notin 'mensual','anual'){throw 'Modalidad no valida'}
 $inicio=[DateTime]::ParseExact((Read-Host 'Fecha inicial: AAAA-MM-DD'),'yyyy-MM-dd',[Globalization.CultureInfo]::InvariantCulture)
 $fin=if($modalidad -eq 'mensual'){$inicio.AddMonths(1).AddDays(-1)}else{$inicio.AddYears(1).AddDays(-1)}
 $revision=[long]1
 if($Renovar){
  $anterior=[long](Read-Host 'Revision instalada actualmente en la empresa del cliente')
  if($anterior -lt 1 -or $anterior -eq [long]::MaxValue){throw 'Revision anterior no valida'}
  $revision=$anterior+1
 }
 Write-Host ('Empresa: '+$empresa.nombre)
 Write-Host ('Identificador: '+$empresa.id)
 Write-Host ('Revision nueva: '+$revision)
 Write-Host ('Modulos: '+($elegidos -join ', '))
 Write-Host ('Usuarios: '+$cupo+' | Vigencia: '+$inicio.ToString('yyyy-MM-dd')+' al '+$fin.ToString('yyyy-MM-dd'))
 Write-Host 'Una renovacion anticipada se activa inmediatamente y sustituye las condiciones anteriores.'
 Write-Host 'La fecha inicial debe haber llegado al importar el archivo. El archivo no activa nada por si solo.'
 if((Read-Host 'Escribe EMITIR para generar el archivo; cualquier otro texto cancela') -cne 'EMITIR'){Write-Host 'Operacion cancelada. No se emitio licencia.';return}
 $directorioClave=Join-Path $env:USERPROFILE 'AppData\Local\KenseiEmisorLicencias'
 $privada=Join-Path $directorioClave 'emisor.dpapi'
 if(!(Test-Path -LiteralPath $privada)){throw 'Falta la clave privada del propietario. No crees otra para reemplazar la existente.'}
 $dll='C:\Proyectos\SistemaContable\backend\Kensei.EmisorLicencias\bin\Debug\net10.0\Kensei.EmisorLicencias.dll'
 if(!(Test-Path -LiteralPath $dll)){throw 'Falta el programa privado de emision'}
 $carpeta=Join-Path $PSScriptRoot 'licencias-emitidas'
 New-Item -ItemType Directory -Path $carpeta -Force|Out-Null
 $id=[guid]::NewGuid().ToString()
 $prefijo=([guid]$empresa.id).ToString()+'-r'+$revision+'-'+$id
 $contrato=Join-Path $carpeta ($prefijo+'-condiciones.json')
 $salida=Join-Path $carpeta ($prefijo+'-licencia.json')
 @{version=1;id=$id;empresaId=$empresa.id;revision=$revision;modalidad=$modalidad;desde=$inicio.ToString('yyyy-MM-dd');hasta=$fin.ToString('yyyy-MM-dd');usuariosActivos=$cupo;modulos=$elegidos}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath $contrato -Encoding UTF8
 & dotnet $dll emitir $privada $contrato $salida
 if($LASTEXITCODE -ne 0){throw 'No se pudo emitir la licencia'}
 @{empresa=$empresa.nombre;empresaId=$empresa.id;revision=$revision;archivo=[IO.Path]::GetFileName($salida);emitidaUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $carpeta ($prefijo+'-registro.json')) -Encoding UTF8
 Write-Host ('Archivo para llevar al cliente: '+$salida)
 Write-Host 'Lleva solo el archivo terminado en -licencia.json; no lleves herramientas ni claves.'
 Write-Host 'En el equipo del cliente, entra como kensei, selecciona la empresa y usa Validar y activar licencia.'
}catch{Write-Host $_.Exception.Message -ForegroundColor Red}
Read-Host 'Pulsa Enter para cerrar'

