$ErrorActionPreference='Stop'
$c=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Configuracion.json') -Raw|ConvertFrom-Json
$permitidos=@((Join-Path $PSScriptRoot 'API\SistemaContable.Api.exe'),(Join-Path $PSScriptRoot 'Runtime\node.exe'))
foreach($port in @($c.Puerto,$c.PuertoApi)){
 foreach($l in @(Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue)){
  $p=Get-CimInstance Win32_Process -Filter "ProcessId=$($l.OwningProcess)"
  if($p.ExecutablePath -notin $permitidos){throw 'Hay otro programa usando un puerto. No se detuvo.'}
  Stop-Process -Id $l.OwningProcess
 }
}
Write-Host 'KENSEI detenido. La base y los reportes se conservan.'
