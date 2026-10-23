$ErrorActionPreference='Stop'
$rutaServidorNexora=Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'tools\ServidorRed.mjs'
. (Join-Path $PSScriptRoot 'tools\Versiones-Kensei.ps1')
$activa=Get-EstadoVersionKensei
$versionServer=if($activa){Join-Path $activa 'ServidorRed.mjs'}else{$null}
$procesosServidorNexora=@(Get-CimInstance Win32_Process -Filter "Name='node.exe'" | Where-Object {$_.CommandLine -and ($_.CommandLine.Contains($rutaServidorNexora) -or ($versionServer -and $_.CommandLine.Contains($versionServer)))})
foreach($procesoServidorNexora in $procesosServidorNexora){Stop-Process -Id $procesoServidorNexora.ProcessId}
Write-Host 'Servidor de pruebas de red detenido. La API y la base de datos no se detuvieron.'
