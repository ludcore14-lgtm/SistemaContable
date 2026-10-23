param([string]$Direccion='192.168.0.21',[int]$Puerto=8080)
$ErrorActionPreference='Stop'
$rutaNexora=Split-Path -Parent $MyInvocation.MyCommand.Path
$ipNexora=$null
if(![System.Net.IPAddress]::TryParse($Direccion,[ref]$ipNexora) -or $ipNexora.AddressFamily -ne [System.Net.Sockets.AddressFamily]::InterNetwork){throw 'Dirección IPv4 inválida.'}
if(!(Get-NetIPAddress -AddressFamily IPv4|Where-Object{$_.IPAddress -eq $Direccion})){throw 'Esa dirección no pertenece a este equipo.'}
if($Puerto -lt 1024 -or $Puerto -gt 65535){throw 'Puerto inválido.'}
try{Invoke-RestMethod http://127.0.0.1:5036/api/auth/empresas | Out-Null}catch{throw 'Inicia primero Iniciar-API.ps1 en este equipo.'}
$env:NEXORA_RED_HOST=$Direccion
$env:NEXORA_RED_PORT=[string]$Puerto
Write-Host "NEXORA ERP disponible en http://${Direccion}:${Puerto}. Mantén este proceso abierto."
. (Join-Path $PSScriptRoot 'tools\Versiones-Kensei.ps1')
$activa=Get-EstadoVersionKensei
if($activa){Test-VersionKensei (Split-Path -Leaf $activa)|Out-Null;$env:NEXORA_WEB_ROOT=Join-Path $activa 'Web';& node (Join-Path $activa 'ServidorRed.mjs')}
else{$env:NEXORA_WEB_ROOT=$null;& node (Join-Path $rutaNexora 'tools/ServidorRed.mjs')}
