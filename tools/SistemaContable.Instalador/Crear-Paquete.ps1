param([string]$Repo=([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))),[string]$Web,[string]$Salida,[string]$SqlInstalador,[string]$Version='1.0.0-rc.2')
$ErrorActionPreference='Stop'
if($Version -notmatch '^1\.0\.0-rc\.[1-9][0-9]*$'){throw 'Usa una entrega candidata 1.0.0-rc.N.'}
if(!$Salida){$Salida=Join-Path $PSScriptRoot 'Salida'}
if(!$Web){$Web=Join-Path $Repo 'frontend\sistema-contable\dist-red'}
if(!(Test-Path -LiteralPath (Join-Path $Web 'index.html'))){throw 'Compila primero la interfaz para instalación local.'}
if(!$SqlInstalador -or !(Test-Path -LiteralPath $SqlInstalador -PathType Leaf)){throw 'Indica el instalador de SQL Server Express con -SqlInstalador.'}
New-Item -ItemType Directory -Force -Path $Salida | Out-Null
$paquete=[IO.Path]::GetFullPath((Join-Path $Salida ('KENSEI-'+$Version+'-win-x64')))
if(Test-Path -LiteralPath $paquete){throw 'La entrega ya existe. Genera otra RC; no se reemplaza una entrega existente.'}
New-Item -ItemType Directory -Path $paquete | Out-Null
$build=Join-Path $Salida ('Compilacion-'+$Version)
$proyectos=@(@{Proyecto=(Join-Path $Repo 'backend\SistemaContable.Api');Destino='API'},@{Proyecto=(Join-Path $PSScriptRoot 'Inicializador');Destino='Inicializador'},@{Proyecto=(Join-Path $Repo 'tools\SistemaContable.Recuperacion');Destino='Recuperacion'})
foreach($p in $proyectos){
 Write-Output ('Compilando '+$p.Destino)
 & dotnet publish $p.Proyecto -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.13 "-p:Version=$Version" --artifacts-path $build -o (Join-Path $paquete $p.Destino) *> (Join-Path $Salida ($p.Destino+'-publicacion.log'))
 if($LASTEXITCODE -ne 0){throw ('No se pudo compilar '+$p.Destino+'. Revisa su registro.')}
}
foreach($dir in @('Runtime','Licencias','Reportes')){New-Item -ItemType Directory -Path (Join-Path $paquete $dir)|Out-Null}
Copy-Item -LiteralPath $Web -Destination (Join-Path $paquete 'Web') -Recurse
foreach($dir in @('Plantillas','Originales')){Copy-Item -LiteralPath (Join-Path $Repo ('Reportes\'+$dir)) -Destination (Join-Path $paquete ('Reportes\'+$dir)) -Recurse}
Copy-Item -LiteralPath (Get-Command node.exe).Source -Destination (Join-Path $paquete 'Runtime\node.exe')
$server=Get-Content -LiteralPath (Join-Path $Repo 'tools\ServidorRed.mjs') -Raw
if(!$server.Contains('KENSEI_API_PORT')){$server=$server.Replace('const root=','const apiPort=Number(process.env.KENSEI_API_PORT??5036);'+"`n"+'const root=').Replace("host:'127.0.0.1:5036'","host:'127.0.0.1:'+apiPort").Replace('port:5036,','port:apiPort,')}
[IO.File]::WriteAllText((Join-Path $paquete 'Runtime\ServidorRed.mjs'),$server)
foreach($f in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Archivos') -File){Copy-Item -LiteralPath $f.FullName -Destination $paquete}
New-Item -ItemType Directory -Path (Join-Path $paquete 'SQLServer') | Out-Null
Copy-Item -LiteralPath $SqlInstalador -Destination (Join-Path $paquete 'SQLServer\SQL2025-SSEI-Expr.exe')
foreach($dir in @('API','Inicializador','Recuperacion')){
 $carpeta=Join-Path $paquete $dir
 $privados=@(Get-ChildItem -LiteralPath $carpeta -Recurse -Force | Where-Object {$_.Name -match '(?i)^appsettings.*\.json$|^empresa\.json$|\.dpapi$|^EmisorPrivado|^Respaldos$|^App_Data$'})|Sort-Object {$_.FullName.Length} -Descending
 foreach($f in $privados){$ruta=[IO.Path]::GetFullPath($f.FullName);if(!$ruta.StartsWith($paquete+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Ruta privada fuera del paquete.'};if(Test-Path -LiteralPath $ruta){Remove-Item -LiteralPath $ruta -Recurse -Force}}
 $settings=@{Jwt=@{Issuer='SistemaContable.Api';Audience='SistemaContable.Frontend';Key='';ExpirationMinutes=60};Logging=@{LogLevel=@{Default='Information';'Microsoft.AspNetCore'='Warning'}};AllowedHosts='localhost;127.0.0.1'}
 $settings|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $carpeta 'appsettings.json') -Encoding utf8
 $publica=Join-Path $Repo 'backend\SistemaContable.Api\Licencias\EmisorPublico.pem'
 New-Item -ItemType Directory -Force -Path (Join-Path $carpeta 'Licencias')|Out-Null
 Copy-Item -LiteralPath $publica -Destination (Join-Path $carpeta 'Licencias\EmisorPublico.pem')
}
Copy-Item -LiteralPath (Join-Path $Repo 'frontend\sistema-contable\package-lock.json') -Destination (Join-Path $paquete 'Licencias\dependencias-web.json')
$nodeLicense=Join-Path $PSScriptRoot 'Node-LICENSE.txt'
if(Test-Path -LiteralPath $nodeLicense){Copy-Item -LiteralPath $nodeLicense -Destination (Join-Path $paquete 'Licencias\Node-LICENSE.txt')}
$assets=Get-Content -LiteralPath (Join-Path $build 'obj\SistemaContable.Api\project.assets.json') -Raw|ConvertFrom-Json
$inventario=@()
foreach($lib in $assets.libraries.PSObject.Properties){if($lib.Value.type -ne 'package'){continue};$cache=Join-Path (Join-Path $env:USERPROFILE '.nuget\packages') $lib.Value.path;$lic=Join-Path $paquete ('Licencias\NuGet\'+$lib.Name.Replace('/','_'));New-Item -ItemType Directory -Force -Path $lic|Out-Null;foreach($file in @(Get-ChildItem -LiteralPath $cache -File|Where-Object {$_.Name -match '(?i)license|licence|notice|\.nuspec$'})){Copy-Item -LiteralPath $file.FullName -Destination $lic};$inventario+=$lib.Name}
$inventario|Set-Content -LiteralPath (Join-Path $paquete 'Licencias\dependencias-api.txt') -Encoding utf8
@{Version=$Version;Estado='Candidata de pruebas';Producto='KENSEI ERP';FechaUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $paquete 'Version.json') -Encoding utf8
$archivos=@(Get-ChildItem -LiteralPath $paquete -Recurse -File|ForEach-Object {@{Ruta=$_.FullName.Substring($paquete.Length+1);Sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
@{Version=$Version;Arquitectura='win-x64';Archivos=$archivos}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $paquete 'Manifest.json') -Encoding utf8
. (Join-Path $paquete 'Comprobar.ps1');Test-Paquete $paquete
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($paquete,($paquete+'.zip'),[IO.Compression.CompressionLevel]::Optimal,$true)
(Get-FileHash -LiteralPath ($paquete+'.zip') -Algorithm SHA256).Hash|Set-Content -LiteralPath ($paquete+'.sha256.txt')
Write-Output ('Paquete terminado: '+$paquete+'.zip')


