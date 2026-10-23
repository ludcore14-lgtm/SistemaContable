param([string]$Modulo='', [string]$Formato='', [string]$EmpresaId='', [switch]$Validar, [switch]$SoloDiseno, [switch]$PrepararSinAbrir)
$ErrorActionPreference='Stop'
$raiz=Split-Path -Parent $MyInvocation.MyCommand.Path
$reportes=Join-Path $raiz 'Reportes'
$modulos=@('Educacion','Consultas','Ventas','Compras','Contabilidad','Produccion','Inventarios','ActivosFijos','Agenda','ClientesProveedores','FEL','Administracion','Recursos Humanos')
function Elegir($items,[string]$mensaje){
 $items=@($items)
 if($items.Count -eq 0){throw 'No hay opciones disponibles.'}
 if($items.Count -eq 1){return $items[0]}
 for($i=0;$i -lt $items.Count;$i++){Write-Host "$($i+1). $($items[$i].Name)"}
 $n=0;if(![int]::TryParse((Read-Host $mensaje),[ref]$n) -or $n -lt 1 -or $n -gt $items.Count){throw 'Seleccion invalida.'}
 return $items[$n-1]
}
function SinEnlace($item){if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'No se permiten enlaces de carpetas o archivos en el selector de reportes.'}}
$empresas=@(Get-ChildItem -LiteralPath (Join-Path $reportes 'Empresas') -Directory | Where-Object {Test-Path -LiteralPath (Join-Path $_.FullName 'Empresa.json')} | Sort-Object Name)
if($EmpresaId){$id=[guid]::Parse($EmpresaId);$empresas=@($empresas|Where-Object{[guid](Get-Content -LiteralPath (Join-Path $_.FullName 'Empresa.json') -Encoding UTF8 -Raw|ConvertFrom-Json).Id -eq $id});if($empresas.Count -ne 1){throw 'No existe una carpeta unica de esa empresa.'}}
$empresa=Elegir $empresas 'Selecciona la empresa';SinEnlace $empresa
$idEmpresa=[guid](Get-Content -LiteralPath (Join-Path $empresa.FullName 'Empresa.json') -Encoding UTF8 -Raw|ConvertFrom-Json).Id
if(!$Modulo){$Modulo=(Elegir @($modulos|Where-Object{(Test-Path -LiteralPath (Join-Path $empresa.FullName $_)) -or (Test-Path -LiteralPath (Join-Path $reportes ('Originales\'+$_)))}|ForEach-Object{[pscustomobject]@{Name=$_}}) 'Selecciona el modulo').Name}
if($Modulo -notin $modulos){throw 'Modulo no valido.'}
$propios=Join-Path $empresa.FullName $Modulo;$originales=Join-Path $reportes ('Originales\'+$Modulo)
if(Test-Path -LiteralPath $propios){SinEnlace (Get-Item -LiteralPath $propios)}
$opciones=@{}
foreach($carpeta in @($originales,$propios)){if(Test-Path -LiteralPath $carpeta){Get-ChildItem -LiteralPath $carpeta -File -Filter '*.frx' | ForEach-Object{SinEnlace $_;$opciones[$_.BaseName]=[pscustomobject]@{Name=$_.BaseName;Archivo=$_.FullName}}}}
if(!$Formato){$Formato=(Elegir @($opciones.Values|Sort-Object Name) 'Selecciona el reporte').Name}
if($Formato.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0 -or $Formato -in @('.','..') -or !$opciones.ContainsKey($Formato)){throw 'Formato no encontrado en este modulo.'}
$archivo=Join-Path $propios ($Formato+'.frx')
if($Validar){return [pscustomobject]@{Empresa=$empresa.Name;Modulo=$Modulo;Formato=$Formato;Archivo=$archivo;Origen=$opciones[$Formato].Archivo;VistaPrevia='Preparacion automatica desde SQL con autenticacion Windows'}}
if(!(Test-Path -LiteralPath $archivo)){New-Item -ItemType Directory -Path $propios -Force|Out-Null;Copy-Item -LiteralPath $opciones[$Formato].Archivo -Destination $archivo}
$respaldo=Join-Path $empresa.FullName ('Respaldos\'+$Modulo);New-Item -ItemType Directory -Path $respaldo -Force|Out-Null
Copy-Item -LiteralPath $archivo -Destination (Join-Path $respaldo ($Formato+'_'+(Get-Date -Format 'yyyyMMdd_HHmmss_fff')+'.frx'))
if(!$SoloDiseno){
 $sql=Join-Path $env:LOCALAPPDATA 'Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB\master.mdf'
 $procesos=@(Get-CimInstance Win32_Process -Filter "Name='sqlservr.exe'" | Where-Object{$_.CommandLine -and $_.CommandLine.IndexOf($sql,[StringComparison]::OrdinalIgnoreCase) -ge 0})
 if($procesos.Count -eq 0){& SqlLocalDB start MSSQLLocalDB;if($LASTEXITCODE -ne 0){throw 'No se pudo iniciar SQL LocalDB.'};$procesos=@(Get-CimInstance Win32_Process -Filter "Name='sqlservr.exe'"|Where-Object{$_.CommandLine -and $_.CommandLine.IndexOf($sql,[StringComparison]::OrdinalIgnoreCase) -ge 0})}
 if($procesos.Count -ne 1 -or !($procesos[0].CommandLine -match '-s(LOCALDB#[A-Za-z0-9]+)')){throw 'No se pudo identificar la instancia SQL de este equipo.'}
 $canal='np:\\.\pipe\'+$Matches[1]+'\tsql\query'
 $antes=$env:KENSEI_EDITOR_SQL
 try{
  $env:KENSEI_EDITOR_SQL='Server='+$canal+';Database=SistemaContableDb;Integrated Security=True;TrustServerCertificate=True;Application Name=KENSEI Editor de reportes'
  $helper=Join-Path $raiz 'tools\SistemaContable.PrepararEditor\bin\Debug\net10.0\SistemaContable.PrepararEditor.dll'
  if(!(Test-Path -LiteralPath $helper)){throw 'Falta compilar la herramienta de vista previa. Contacta al administrador.'}
  & dotnet $helper --archivo $archivo --empresa $idEmpresa.ToString() --raiz $raiz
  if($LASTEXITCODE -ne 0){throw 'No se pudo preparar la vista previa. El editor no se abrió. El respaldo está en la carpeta de la empresa.'}
 }finally{$env:KENSEI_EDITOR_SQL=$antes}
}
Write-Host "Formato: $archivo"
Write-Host 'Ctrl+S guarda el diseño. Los datos de vista previa pueden contener información real de la empresa.'
if(!$PrepararSinAbrir){Start-Process -FilePath (Join-Path $raiz 'tools\FastReportDesigner\Designer.exe') -ArgumentList ('"'+$archivo+'"') -WindowStyle Normal}
