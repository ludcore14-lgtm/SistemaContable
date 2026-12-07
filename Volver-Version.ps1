param([string]$Nombre,[string]$Confirmacion)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'tools\Versiones-Kensei.ps1')
if(!$Nombre){Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Versiones') -Directory|ForEach-Object {Write-Host $_.Name};$Nombre=Read-Host 'Nombre de la versión a activar'}
$manifest=Test-VersionKensei $Nombre
Set-ConexionVersionKensei
$estado=(Invoke-HerramientaVersionKensei -Argumentos @('esquema','.','.'))|ConvertFrom-Json
if($estado.base -ne $manifest.Base -or $estado.huella -ne $manifest.HuellaBase){throw 'La estructura o la base activa cambió desde esta versión. Se bloqueó el regreso automático. Revisa compatibilidad y usa una recuperación separada si hace falta.'}
Write-Host 'Se reiniciará KENSEI y terminarán las sesiones. Los datos y reportes actuales se conservarán.'
Write-Host 'Aunque la estructura coincida, valida que las reglas de negocio de esa versión acepten los datos actuales.'
if(!$Confirmacion){$Confirmacion=Read-Host 'Escribe VOLVER para continuar'}
if($Confirmacion -cne 'VOLVER'){Write-Host 'Sin cambios.';return}
# Preserve the current working application and a fresh data backup before switching.
New-VersionKensei ('antes_volver_'+(Get-Date -Format 'yyyyMMdd_HHmmss'))
& (Join-Path $PSScriptRoot 'Detener-Nexora-Red.ps1')
& (Join-Path $PSScriptRoot 'Detener-API.ps1')
# Check again with the application stopped before changing the pointer.
$estado=(Invoke-HerramientaVersionKensei -Argumentos @('esquema','.','.'))|ConvertFrom-Json
if($estado.huella -ne $manifest.HuellaBase){throw 'La estructura cambió durante la operación. No se activó la versión. Reinicia KENSEI y revisa el cambio.'}
$dir=Join-Path $PSScriptRoot 'Instalacion';New-Item -ItemType Directory -Force -Path $dir|Out-Null
$pointer=Join-Path $dir 'Activa.json';$anterior=$null;if(Test-Path -LiteralPath $pointer){$anterior=Get-Content -LiteralPath $pointer -Raw}
$nuevo=@{Id=$Nombre;FechaUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json
$temp=Join-Path $dir 'Activa.nueva.json';$nuevo|Set-Content -LiteralPath $temp -Encoding UTF8;Move-Item -LiteralPath $temp -Destination $pointer -Force
try{
    Start-Process powershell.exe -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $PSScriptRoot 'Iniciar-API.ps1') -RedirectStandardOutput (Join-Path $PSScriptRoot 'outputs\version-api.log') -RedirectStandardError (Join-Path $PSScriptRoot 'outputs\version-api-error.log')
    $ok=$false;for($i=0;$i -lt 45;$i++){try{Invoke-RestMethod 'http://127.0.0.1:5036/api/auth/empresas'|Out-Null;$ok=$true;break}catch{Start-Sleep -Seconds 1}}
    if(!$ok){throw 'La versión no respondió al iniciar.'}
    Start-Process powershell.exe -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $PSScriptRoot 'Iniciar-Nexora-Red.ps1') -RedirectStandardOutput (Join-Path $PSScriptRoot 'outputs\version-red.log') -RedirectStandardError (Join-Path $PSScriptRoot 'outputs\version-red-error.log')
    $webOk=$false;for($i=0;$i -lt 30;$i++){try{Invoke-WebRequest 'http://192.168.0.24:8080/' -UseBasicParsing|Out-Null;$webOk=$true;break}catch{Start-Sleep -Seconds 1}}
    if(!$webOk){throw 'El acceso de red no inició.'}
    Write-Host "Versión activa: $Nombre. Inicia sesión y valida diagnósticos, documentos y reportes."
}catch{
    & (Join-Path $PSScriptRoot 'Detener-API.ps1')
    if($anterior){$anterior|Set-Content -LiteralPath $pointer -Encoding UTF8}else{Remove-Item -LiteralPath $pointer}
    Start-Process powershell.exe -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $PSScriptRoot 'Iniciar-API.ps1') -RedirectStandardOutput (Join-Path $PSScriptRoot 'outputs\version-api.log') -RedirectStandardError (Join-Path $PSScriptRoot 'outputs\version-api-error.log')
    Start-Process powershell.exe -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $PSScriptRoot 'Iniciar-Nexora-Red.ps1')
    throw 'No se pudo activar la versión. Se restauró la selección anterior; revisa el arranque y vuelve a iniciar el acceso de red.'
}
