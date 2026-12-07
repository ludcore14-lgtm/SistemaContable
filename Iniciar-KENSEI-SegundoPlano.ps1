param([string]$Carpeta='C:\Proyectos\SistemaContable',[string]$Direccion='127.0.0.1',[int]$Puerto=8080,[switch]$Comprobar,[switch]$SoloLocal)
$ErrorActionPreference='Stop'
$Carpeta=[IO.Path]::GetFullPath($Carpeta)
foreach($archivo in @('Iniciar-API.ps1','Iniciar-Nexora-Red.ps1')){if(!(Test-Path -LiteralPath (Join-Path $Carpeta $archivo) -PathType Leaf)){throw "No se encuentra $archivo en $Carpeta"}}
function Disponible([string]$Url){try{Invoke-WebRequest $Url -UseBasicParsing -TimeoutSec 3|Out-Null;return $true}catch{return $false}}
$api='http://127.0.0.1:5036/api/auth/empresas';$web="http://${Direccion}:${Puerto}/"
if($Comprobar){Write-Host ('API disponible: '+(Disponible $api));Write-Host ('Web disponible: '+(Disponible $web));return}
$logs=Join-Path $Carpeta 'outputs';New-Item -ItemType Directory -Force -Path $logs|Out-Null
$sello=Get-Date -Format yyyyMMdd_HHmmss
if(!(Disponible $api)){
 Start-Process powershell.exe -WindowStyle Hidden -WorkingDirectory $Carpeta -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+(Join-Path $Carpeta 'Iniciar-API.ps1')+'"') -RedirectStandardOutput (Join-Path $logs "arranque-api-$sello.log") -RedirectStandardError (Join-Path $logs "arranque-api-$sello-error.log")
 $ok=$false;foreach($i in 1..45){if(Disponible $api){$ok=$true;break};Start-Sleep -Seconds 1};if(!$ok){throw 'La API no inició. Revisa los archivos arranque-api en outputs.'}
}
if(!(Disponible $web)){
 Start-Process powershell.exe -WindowStyle Hidden -WorkingDirectory $Carpeta -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+(Join-Path $Carpeta 'Iniciar-Nexora-Red.ps1')+'"'),'-Direccion',$Direccion,'-Puerto',$Puerto -RedirectStandardOutput (Join-Path $logs "arranque-red-$sello.log") -RedirectStandardError (Join-Path $logs "arranque-red-$sello-error.log")
 $ok=$false;foreach($i in 1..20){if(Disponible $web){$ok=$true;break};Start-Sleep -Seconds 1};if(!$ok){throw 'La web no inició. Comprueba IP local y archivos arranque-red en outputs.'}
}
Write-Host "KENSEI disponible en $web"
if(!$SoloLocal){
 $panelConfig=Join-Path $PSScriptRoot 'Herramientas-Kensei\Internos\Configuracion.json'
 if(!(Test-Path -LiteralPath $panelConfig)){throw 'No se encuentra la configuración del acceso público.'}
 $conexionRoot=(Get-Content -LiteralPath $panelConfig -Raw|ConvertFrom-Json).Conexion
 $conexion=Join-Path $conexionRoot 'Iniciar-conexion-Kensei.ps1'
 if(!(Test-Path -LiteralPath $conexion -PathType Leaf)){throw "No se encuentra el inicio del acceso público: $conexion"}
 & $conexion
}




