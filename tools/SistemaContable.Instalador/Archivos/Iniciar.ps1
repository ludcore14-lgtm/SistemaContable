param([switch]$SinNavegador)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Comprobar.ps1')
$config=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Configuracion.json') -Raw|ConvertFrom-Json
if($config.UsuarioWindows -ne [Security.Principal.WindowsIdentity]::GetCurrent().Name){throw 'Inicia con la cuenta de Windows que instalo KENSEI.'}
$mutex=New-Object Threading.Mutex($false,('Local\KENSEI_'+$config.Base))
if(!$mutex.WaitOne(0)){Write-Host 'El inicio ya esta en proceso.';return}
try {
 $puertos=@([int]$config.PuertoApi,[int]$config.Puerto)
 $ejecutables=@((Join-Path $PSScriptRoot 'API\SistemaContable.Api.exe'),(Join-Path $PSScriptRoot 'Runtime\node.exe'))
 $arrancar=@()
 for($i=0;$i -lt 2;$i++){
  $listen=@(Get-NetTCPConnection -State Listen -LocalPort $puertos[$i] -ErrorAction SilentlyContinue)
  if($listen.Count){foreach($l in $listen){$p=Get-CimInstance Win32_Process -Filter "ProcessId=$($l.OwningProcess)";if($p.ExecutablePath -ne $ejecutables[$i]){throw "El puerto $($puertos[$i]) pertenece a otro programa."}};$arrancar+=$false}else{$arrancar+=$true}
 }
 if(!(Test-SqlExpressKensei $config.ServidorSql)){throw 'No se puede conectar a SQL Server Express. Comprueba que el servicio SQL Server (SQLEXPRESS) esta iniciado.'}
 $stamp=Get-Date -Format yyyyMMdd_HHmmss
 if($arrancar[0]){
  $env:ConnectionStrings__DefaultConnection='Server='+$config.ServidorSql+';Database='+$config.Base+';Trusted_Connection=True;TrustServerCertificate=True'
  $env:Jwt__Key=[Net.NetworkCredential]::new('',(ConvertTo-SecureString $config.JwtProtegido)).Password
  $env:ASPNETCORE_ENVIRONMENT='Production';$env:ASPNETCORE_URLS='http://127.0.0.1:'+$config.PuertoApi
  $env:Reportes__Directorio=Join-Path $PSScriptRoot 'Reportes';$env:Respaldos__Directorio=Join-Path $PSScriptRoot 'Respaldos';$env:Fel__DirectorioConfiguracion=Join-Path $PSScriptRoot 'ConfiguracionFEL'
  try{Start-Process -FilePath $ejecutables[0] -WorkingDirectory $PSScriptRoot -ArgumentList '--contentRoot',('"'+(Join-Path $PSScriptRoot 'API')+'"') -WindowStyle Hidden -RedirectStandardOutput (Join-Path $PSScriptRoot "Logs\api-$stamp.log") -RedirectStandardError (Join-Path $PSScriptRoot "Logs\api-$stamp-error.log")}finally{$env:Jwt__Key=$null;$env:ConnectionStrings__DefaultConnection=$null}
 }
 $ok=$false;foreach($n in 1..45){try{Invoke-WebRequest "http://127.0.0.1:$($config.PuertoApi)/api/auth/empresas" -UseBasicParsing -TimeoutSec 2 | Out-Null;$ok=$true;break}catch{Start-Sleep -Seconds 1}}
 if(!$ok){throw 'La API no inicio. Revisa la carpeta Logs.'}
 if($arrancar[1]){
  $env:NEXORA_WEB_ROOT=Join-Path $PSScriptRoot 'Web';$env:KENSEI_RED_HOST='0.0.0.0';$env:NEXORA_RED_PORT=[string]$config.Puerto;$env:KENSEI_API_PORT=[string]$config.PuertoApi
  Start-Process -FilePath $ejecutables[1] -WorkingDirectory $PSScriptRoot -ArgumentList ('"'+(Join-Path $PSScriptRoot 'Runtime\ServidorRed.mjs')+'"') -WindowStyle Hidden -RedirectStandardOutput (Join-Path $PSScriptRoot "Logs\web-$stamp.log") -RedirectStandardError (Join-Path $PSScriptRoot "Logs\web-$stamp-error.log")
 }
 $url='http://127.0.0.1:'+$config.Puerto+'/'
 if($config.CodigoInstitucion){$url+='?institucion='+[uri]::EscapeDataString([string]$config.CodigoInstitucion)}
 $ok=$false;foreach($n in 1..15){try{Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 2|Out-Null;$ok=$true;break}catch{Start-Sleep -Seconds 1}}
 if(!$ok){throw 'La web no inicio. Revisa la carpeta Logs.'}
 $urlVisible='http://kenseierp'+$(if([int]$config.Puerto -ne 80){':'+$config.Puerto}else{''})+'/'
 if($config.CodigoInstitucion){$urlVisible+='?institucion='+[uri]::EscapeDataString([string]$config.CodigoInstitucion)}
 Write-Host "KENSEI disponible en $urlVisible"
 if(!$SinNavegador){Start-Process $urlVisible}
} finally {$mutex.ReleaseMutex();$mutex.Dispose()}
