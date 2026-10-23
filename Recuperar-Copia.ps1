param([string]$Paquete)
$ErrorActionPreference='Stop'
$raiz=$PSScriptRoot
if(!$Paquete){$Paquete=Read-Host 'Ruta completa del respaldo ZIP'}
$Paquete=$Paquete.Trim('"')
if(!(Test-Path -LiteralPath $Paquete -PathType Leaf)){throw 'No se encuentra el paquete.'}
$instancia=Join-Path $env:LOCALAPPDATA 'Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB\master.mdf'
$procesos=@(Get-CimInstance Win32_Process -Filter "Name='sqlservr.exe'" | Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($instancia,[StringComparison]::OrdinalIgnoreCase) -ge 0})
if($procesos.Count -eq 0){ & SqlLocalDB start MSSQLLocalDB; if($LASTEXITCODE -ne 0){throw "No se pudo iniciar SQL LocalDB."}; $procesos=@(Get-CimInstance Win32_Process -Filter "Name='sqlservr.exe'" | Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($instancia,[StringComparison]::OrdinalIgnoreCase) -ge 0})}
if($procesos.Count -ne 1 -or !($procesos[0].CommandLine -match '-s(LOCALDB#[A-Za-z0-9]+)')){throw 'Inicia SQL LocalDB con Iniciar-API y vuelve a intentarlo.'}
$canal='np:\\.\pipe\'+$Matches[1]+'\tsql\query'
$env:ConnectionStrings__DefaultConnection='Server='+$canal+';Database=SistemaContableDb;Trusted_Connection=True;TrustServerCertificate=True'
$nombre='KENSEI_Recuperacion_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[Guid]::NewGuid().ToString('N').Substring(0,6)
$destino=Join-Path (Join-Path $raiz 'Recuperaciones') $nombre
& dotnet run --project (Join-Path $raiz 'tools\SistemaContable.Recuperacion') --no-launch-profile -- $Paquete $nombre $destino
if($LASTEXITCODE -ne 0){throw 'La recuperación no se completó.'}
