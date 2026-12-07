param([Parameter(Mandatory=$true)][string]$Destino,[switch]$NoIniciar)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Comprobar.ps1')
Test-Paquete $PSScriptRoot
$Destino=[IO.Path]::GetFullPath($Destino).TrimEnd('\')
$fuente=[IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
if($Destino -eq $fuente -or $Destino.StartsWith($fuente+'\',[StringComparison]::OrdinalIgnoreCase) -or $fuente.StartsWith($Destino+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Extrae el paquete fuera de la instalación existente.'}
$configPath=Join-Path $Destino 'Configuracion.json'
if(!(Test-Path -LiteralPath $configPath -PathType Leaf)){throw 'No es una instalación compatible. No se modificó.'}
$config=Get-Content -LiteralPath $configPath -Raw|ConvertFrom-Json
if($config.Base -notmatch '^KENSEI_[a-f0-9]{16}$' -or $config.UsuarioWindows -ne [Security.Principal.WindowsIdentity]::GetCurrent().Name){throw 'La instalación debe pertenecer a esta cuenta de Windows y usar una base KENSEI.'}
if(!(Test-SqlExpressKensei $config.ServidorSql)){throw 'SQL Server no está disponible.'}
$nueva=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Version.json') -Raw|ConvertFrom-Json
Write-Host ('Se aplicará KENSEI '+$nueva.Version+' a '+$Destino)
$anterior=Join-Path $Destino ('Recuperaciones\Anterior_'+(Get-Date -Format 'yyyyMMdd_HHmmss_ffff'))
New-Item -ItemType Directory -Force -Path $anterior | Out-Null
& (Join-Path $Destino 'Detener.ps1')
$conexionAnterior=$env:ConnectionStrings__DefaultConnection
try {
 $env:ConnectionStrings__DefaultConnection='Server='+$config.ServidorSql+';Database='+$config.Base+';Trusted_Connection=True;TrustServerCertificate=True'
 & (Join-Path $PSScriptRoot 'Recuperacion\SistemaContable.Recuperacion.exe') crear (Join-Path $Destino 'Reportes') (Join-Path $Destino 'Respaldos')
 if($LASTEXITCODE -ne 0){throw 'No se verificó el respaldo; la actualización se detuvo.'}
 foreach($nombre in @('API','Web','Inicializador','Runtime','Recuperacion')){if(Test-Path -LiteralPath (Join-Path $Destino $nombre)){Copy-Item -LiteralPath (Join-Path $Destino $nombre) -Destination (Join-Path $anterior $nombre) -Recurse}}
 foreach($nombre in @('Iniciar.ps1','Detener.ps1','Comprobar.ps1','Version.json')){if(Test-Path -LiteralPath (Join-Path $Destino $nombre)){Copy-Item -LiteralPath (Join-Path $Destino $nombre) -Destination $anterior}}
 foreach($nombre in @('API','Web','Inicializador','Runtime','Recuperacion')){
  # Both resolved paths are verified within the explicitly selected installation.
  $actual=[IO.Path]::GetFullPath((Join-Path $Destino $nombre));$copia=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot $nombre))
  if(!$actual.StartsWith($Destino+'\',[StringComparison]::OrdinalIgnoreCase) -or !$copia.StartsWith($fuente+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Ruta de actualización inválida.'}
  if(Test-Path -LiteralPath $actual){Move-Item -LiteralPath $actual -Destination (Join-Path $anterior ($nombre+'_original'))}
  Copy-Item -LiteralPath $copia -Destination $actual -Recurse
 }
 # Only reference layouts are refreshed. Customer layouts and mail settings remain in place.
 foreach($nombre in @('Originales','Plantillas')){Copy-Item -LiteralPath (Join-Path $PSScriptRoot ('Reportes\'+$nombre)) -Destination (Join-Path $Destino 'Reportes') -Recurse -Force}
 $datos=@{Server=$config.ServidorSql;Database=$config.Base;SoloMigrar=$true}|ConvertTo-Json -Compress
 $encodingAnterior=$OutputEncoding
 try {$OutputEncoding=New-Object Text.UTF8Encoding($false);$datos | & (Join-Path $Destino 'Inicializador\Inicializador.exe') *> (Join-Path $Destino 'Logs\actualizacion.log')}finally{$OutputEncoding=$encodingAnterior;$datos=$null}
 if($LASTEXITCODE -ne 0){throw 'La migración no terminó. Mantén el sistema detenido y conserva el respaldo para recuperación.'}
 $codigoInstitucion=[regex]::Match([IO.File]::ReadAllText((Join-Path $Destino 'Logs\actualizacion.log')),'(?m)^Identificador de institución: ([A-Z0-9-]{2,64})\s*$').Groups[1].Value
 if($codigoInstitucion){$config|Add-Member -NotePropertyName CodigoInstitucion -NotePropertyValue $codigoInstitucion -Force;$config|ConvertTo-Json -Depth 10|Set-Content -LiteralPath $configPath -Encoding UTF8}
 foreach($nombre in @('Iniciar.ps1','Detener.ps1','Comprobar.ps1','Version.json')){Copy-Item -LiteralPath (Join-Path $PSScriptRoot $nombre) -Destination $Destino -Force}
 Write-Host ('Actualización terminada. Versión anterior y respaldo conservados en '+$anterior)
 if(!$NoIniciar){& (Join-Path $Destino 'Iniciar.ps1') -SinNavegador}
}finally{$env:ConnectionStrings__DefaultConnection=$conexionAnterior}
