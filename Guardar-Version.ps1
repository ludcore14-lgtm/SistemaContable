param([string]$Nombre=('estable_'+(Get-Date -Format 'yyyyMMdd_HHmmss')))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'tools\Versiones-Kensei.ps1')
New-VersionKensei $Nombre
Write-Host 'La copia contiene la aplicación y su configuración local. Consérvala protegida; no la subas a GitHub.'
