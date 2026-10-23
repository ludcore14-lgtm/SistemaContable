$ErrorActionPreference='Stop'
$principalNexora=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principalNexora.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Abre este archivo con PowerShell como administrador para habilitar el acceso desde la red.'}
if(!(Get-NetFirewallRule -Name 'NexoraERP-PruebasLAN-8080' -ErrorAction SilentlyContinue)){New-NetFirewallRule -Name 'NexoraERP-PruebasLAN-8080' -DisplayName 'NEXORA ERP - pruebas LAN 8080' -Description 'Solo Wi-Fi y subred local para pruebas del ERP.' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 8080 -LocalAddress 192.168.0.21 -RemoteAddress LocalSubnet -InterfaceAlias 'Wi-Fi' -Profile Any -Program 'C:\Program Files\nodejs\node.exe'|Out-Null}
Write-Host 'Acceso de pruebas habilitado: http://192.168.0.21:8080'
Read-Host 'Presiona Enter para cerrar'
