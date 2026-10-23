$ErrorActionPreference='Stop'
$rutaNexoraApi=Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'backend\SistemaContable.Api'
$rutaExeNexora=Join-Path $rutaNexoraApi 'bin\Debug\net10.0\SistemaContable.Api.exe'
$rutaDllNexora=Join-Path $rutaNexoraApi 'bin\Debug\net10.0\SistemaContable.Api.dll'
. (Join-Path $PSScriptRoot 'tools\Versiones-Kensei.ps1')
$activa=Get-EstadoVersionKensei
$versionDll=if($activa){Join-Path $activa 'API\SistemaContable.Api.dll'}else{$null}
$escuchasNexora=@(Get-NetTCPConnection -State Listen -LocalPort 5036 -ErrorAction SilentlyContinue)
$idsNexora=@($escuchasNexora | Select-Object -ExpandProperty OwningProcess -Unique)
if($idsNexora.Count -eq 0){Write-Host 'La API de NEXORA ya está detenida.';return}
foreach($idNexora in $idsNexora){
 $procesoNexora=Get-CimInstance Win32_Process -Filter "ProcessId=$idNexora"
 $esVersion=$versionDll -and $procesoNexora.Name -eq 'dotnet.exe' -and $procesoNexora.CommandLine -and $procesoNexora.CommandLine.Contains($versionDll)
 $esApiNexora=$esVersion -or $procesoNexora.ExecutablePath -eq $rutaExeNexora -or ($procesoNexora.Name -eq 'dotnet.exe' -and $procesoNexora.CommandLine -and $procesoNexora.CommandLine.Contains($rutaDllNexora))
 if(!$esApiNexora){throw 'El puerto 5036 pertenece a otro proceso. No se detuvo.'}
}
foreach($idNexora in $idsNexora){Stop-Process -Id $idNexora}
Write-Host 'API de NEXORA detenida. La base de datos se conserva.'
