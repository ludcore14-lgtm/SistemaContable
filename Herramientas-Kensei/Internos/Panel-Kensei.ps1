param([ValidateSet('Menu','Estado','IniciarLocal','IniciarInternet','DetenerInternet','DetenerTodo')][string]$Accion='Menu')
$ErrorActionPreference='Stop'
$config=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Configuracion.json') -Raw|ConvertFrom-Json
$centro=Split-Path -Parent $PSScriptRoot
function Comprobar([string]$url){try{return (Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 5 -Headers @{'ngrok-skip-browser-warning'='true'}).StatusCode -eq 200}catch{return $false}}
function Estado {
 Write-Host ('Puerta local: '+(Comprobar 'http://127.0.0.1:15037/api/auth/empresas'))
 $archivo = [IO.Path]::GetFullPath((Join-Path $config.Conexion '../work/ngrok/instituciones.json'))
 if (Test-Path -LiteralPath $archivo) {
  $registro = Get-Content -LiteralPath $archivo -Raw | ConvertFrom-Json
  foreach ($empresa in $registro.instituciones) {
   Write-Host ('API '+$empresa.nombre+': '+(Comprobar ($empresa.upstream.TrimEnd('/')+'/api/auth/empresas')))
   Write-Host ('Directorio '+$empresa.codigo+': '+(Comprobar ('https://daringly-baton-crinkly.ngrok-free.dev/api/auth/institucion/'+[uri]::EscapeDataString([string]$empresa.codigo))))
  }
 }
 Write-Host ('Sitio Kensei: '+(Comprobar $config.WebPublica))
}
function Ejecutar([string]$accion){
 switch($accion){
  'Estado' {Estado}
  'IniciarLocal' {& (Join-Path $config.Raiz 'Iniciar-KENSEI-SegundoPlano.ps1') -Direccion '127.0.0.1' -SoloLocal;Write-Host 'Kensei local iniciado: http://127.0.0.1:8080/'}
  'IniciarInternet' {& (Join-Path $config.Raiz 'Iniciar-KENSEI-SegundoPlano.ps1') -Direccion '127.0.0.1' -Puerto 8080;Estado;Write-Host ('Acceso: '+$config.WebPublica)}
  'DetenerInternet' {& (Join-Path $config.Conexion 'Detener-conexion-Kensei.ps1')}
  'DetenerTodo' {Ejecutar 'DetenerInternet';& (Join-Path $config.Raiz 'Detener-Nexora-Red.ps1');& (Join-Path $config.Raiz 'Detener-API.ps1');Write-Host 'Aplicacion y conexion detenidas. La base de datos se conserva.'}
 }
}
if($Accion -ne 'Menu'){Ejecutar $Accion;return}
do {
 Write-Host ''
 Write-Host 'KENSEI - CENTRO DE HERRAMIENTAS'
 Write-Host '1. Iniciar Kensei con acceso por Internet'
 Write-Host '2. Iniciar solo en esta computadora'
 Write-Host '3. Ver estado de los servicios'
 Write-Host '4. Detener solo la conexion de Internet'
 Write-Host '5. Detener Kensei y su conexion'
 Write-Host '6. Abrir herramientas de reportes'
 Write-Host '7. Abrir copias y versiones'
 Write-Host '8. Abrir herramientas de licencias'
 Write-Host '0. Salir'
 $opcion=Read-Host 'Selecciona una opcion'
 try {switch($opcion){
  '1' {Ejecutar 'IniciarInternet'}
  '2' {Ejecutar 'IniciarLocal'}
  '3' {Estado}
  '4' {Ejecutar 'DetenerInternet'}
  '5' {if((Read-Host 'Terminaran las sesiones abiertas. Escribe DETENER') -ceq 'DETENER'){Ejecutar 'DetenerTodo'}}
  '6' {Start-Process explorer.exe -ArgumentList ('"'+(Join-Path $centro 'Reportes')+'"')}
  '7' {Start-Process explorer.exe -ArgumentList ('"'+(Join-Path $centro 'Copias-y-versiones')+'"')}
  '8' {Start-Process explorer.exe -ArgumentList ('"'+(Join-Path $centro 'Licencias')+'"')}
 }}catch{Write-Host $_.Exception.Message -ForegroundColor Red}
}while($opcion -ne '0')

