$ErrorActionPreference='Stop'
function Get-HuellaArchivoKensei([string]$Ruta){
    $sha=[Security.Cryptography.SHA256]::Create();$stream=[IO.File]::OpenRead($Ruta)
    try{return ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-','')}finally{$stream.Dispose();$sha.Dispose()}
}
function Get-RaizKensei { Split-Path -Parent $PSScriptRoot }
function Get-VersionKensei([string]$Id) {
    if($Id -notmatch '^[A-Za-z0-9][A-Za-z0-9_-]{0,79}$'){throw 'Nombre de versión inválido.'}
    $root=Join-Path (Get-RaizKensei) 'Versiones'
    $path=Join-Path $root $Id
    if((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'No se permiten enlaces en las versiones.'}
    return $path
}
function Get-EstadoVersionKensei {
    $raiz=Get-RaizKensei
    $archivo=Join-Path $raiz 'Instalacion\Activa.json'
    if(Test-Path -LiteralPath $archivo){$id=(Get-Content -LiteralPath $archivo -Raw|ConvertFrom-Json).Id;return Get-VersionKensei $id}
    return $null
}
function Set-ConexionVersionKensei {
    $instancia=Join-Path $env:LOCALAPPDATA 'Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB\master.mdf'
    $procesos=@(Get-CimInstance Win32_Process -Filter "Name='sqlservr.exe'"|Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($instancia,[StringComparison]::OrdinalIgnoreCase) -ge 0})
    if($procesos.Count -ne 1 -or !($procesos[0].CommandLine -match '-s(LOCALDB#[A-Za-z0-9]+)')){throw 'Inicia SQL LocalDB antes de preparar una versión.'}
    $canal='np:\\.\pipe\'+$Matches[1]+'\tsql\query'
    $inicio=Get-Content -LiteralPath (Join-Path (Get-RaizKensei) 'Iniciar-API.ps1') -Raw
    $base='SistemaContableDb';if($inicio -match 'Database=([^;''"]+);'){$base=$Matches[1]}
    $env:ConnectionStrings__DefaultConnection='Server='+$canal+';Database='+$base+';Trusted_Connection=True;TrustServerCertificate=True'
}
function Invoke-HerramientaVersionKensei([string[]]$Argumentos){
    $dll=Join-Path (Get-RaizKensei) 'tools\SistemaContable.Recuperacion\bin\Debug\net10.0\SistemaContable.Recuperacion.dll'
    if(!(Test-Path -LiteralPath $dll)){throw 'Compila primero la herramienta SistemaContable.Recuperacion.'}
    $salida=& dotnet $dll @Argumentos
    if($LASTEXITCODE -ne 0){throw 'No se completó la comprobación o respaldo de la base. No se activó ninguna versión.'}
    return $salida
}
function Test-VersionKensei([string]$Id){
    $path=Get-VersionKensei $Id
    $m=Get-Content -LiteralPath (Join-Path $path 'Manifest.json') -Raw|ConvertFrom-Json
    if($m.Id -ne $Id -or $m.Esquema -ne 1){throw 'Manifiesto de versión inválido.'}
    if(!$m.Archivos -or $m.Archivos.Count -gt 20000){throw 'Lista de archivos de versión inválida.'}
    $nombres=@{}
    foreach($f in $m.Archivos){
        if($f.Ruta -match '(^[/\\]|:|(^|[/\\])\.\.?([/\\]|$))' -or $nombres.ContainsKey($f.Ruta)){throw 'Ruta repetida o inválida en la versión.'};$nombres[$f.Ruta]=$true
        $full=[IO.Path]::GetFullPath((Join-Path $path $f.Ruta));if(!$full.StartsWith($path+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Archivo fuera de la versión.'}
        if(!(Test-Path -LiteralPath $full -PathType Leaf) -or ((Get-Item -LiteralPath $full).Attributes -band [IO.FileAttributes]::ReparsePoint) -or (Get-HuellaArchivoKensei $full) -ne $f.Sha256){throw 'Archivo faltante o alterado en la versión.'}
    }
    foreach($required in @('API/SistemaContable.Api.dll','Web/index.html','ServidorRed.mjs')){if(!$nombres.ContainsKey($required)){throw 'Versión incompleta.'}}
    $reales=@(Get-ChildItem -LiteralPath $path -Recurse -File|Where-Object {$_.FullName -ne (Join-Path $path 'Manifest.json')})
    if($reales.Count -ne $m.Archivos.Count){throw 'Hay archivos adicionales no verificados en la versión.'}
    return $m
}
function New-VersionKensei([string]$Id){
    $raiz=Get-RaizKensei;$path=Get-VersionKensei $Id
    if(Test-Path -LiteralPath $path){throw 'Esa versión ya existe. Usa otro nombre.'}
    Set-ConexionVersionKensei
    $estado=(Invoke-HerramientaVersionKensei -Argumentos @('esquema','.','.'))|ConvertFrom-Json
    Invoke-HerramientaVersionKensei -Argumentos @('crear',(Join-Path $raiz 'Reportes'),(Join-Path $raiz 'Respaldos'))|Write-Host
    $active=Get-EstadoVersionKensei
    # Una versión nueva siempre toma los artefactos que se acaban de compilar.
    # La versión activa se conserva como punto de regreso; no debe sustituir la compilación nueva.
    $api=Join-Path $raiz 'backend\SistemaContable.Api\bin\Debug\net10.0';$web=Join-Path $raiz 'frontend\sistema-contable\dist-red';$server=Join-Path $raiz 'tools\ServidorRed.mjs'
    if(!(Test-Path -LiteralPath (Join-Path $api 'SistemaContable.Api.dll')) -or !(Test-Path -LiteralPath (Join-Path $web 'index.html'))){throw 'Compila la API y la pantalla antes de preparar la versión.'}
    New-Item -ItemType Directory -Path $path -Force|Out-Null
    Copy-Item -LiteralPath $api -Destination (Join-Path $path 'API') -Recurse
    Copy-Item -LiteralPath $web -Destination (Join-Path $path 'Web') -Recurse
    Copy-Item -LiteralPath $server -Destination (Join-Path $path 'ServidorRed.mjs')
    $files=@(Get-ChildItem -LiteralPath $path -Recurse -File|ForEach-Object {[pscustomobject]@{Ruta=$_.FullName.Substring($path.Length+1).Replace('\','/');Sha256=(Get-HuellaArchivoKensei $_.FullName)}})
    $backup=Get-ChildItem -LiteralPath (Join-Path $raiz 'Respaldos') -Filter 'KENSEI_*.zip'|Sort-Object CreationTimeUtc -Descending|Select-Object -First 1
    $manifest=[ordered]@{Esquema=1;Id=$Id;FechaUtc=[DateTime]::UtcNow.ToString('o');Base=$estado.base;HuellaBase=$estado.huella;RespaldoDatos=$backup.Name;Archivos=$files}
    $manifest|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $path 'Manifest.json') -Encoding UTF8
    Test-VersionKensei $Id|Out-Null
    Write-Host "Versión guardada y verificada: $Id"
}
