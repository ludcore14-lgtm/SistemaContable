$ErrorActionPreference = 'Stop'
$rutaProyectoApi = 'C:\Proyectos\SistemaContable\backend\SistemaContable.Api'
$rutaInstanciaSql = Join-Path $env:LOCALAPPDATA 'Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB\master.mdf'
function BuscarInstanciaSql {
    @(Get-CimInstance Win32_Process -Filter "Name='sqlservr.exe'" | Where-Object {
        $_.CommandLine -and $_.CommandLine.IndexOf($rutaInstanciaSql, [StringComparison]::OrdinalIgnoreCase) -ge 0
    })
}
$procesosInstanciaSql = @(BuscarInstanciaSql)
if ($procesosInstanciaSql.Count -eq 0) {
    & SqlLocalDB start MSSQLLocalDB
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo iniciar SQL LocalDB. Revisa el mensaje anterior.' }
    $procesosInstanciaSql = @(BuscarInstanciaSql)
}
if ($procesosInstanciaSql.Count -ne 1 -or -not ($procesosInstanciaSql[0].CommandLine -match '-s(LOCALDB#[A-Za-z0-9]+)')) {
    throw 'No se pudo identificar una instancia SQL local unica de tu usuario. No se modifico la base de datos.'
}
$canalInstanciaSql = 'np:\\.\pipe\' + $Matches[1] + '\tsql\query'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__DefaultConnection = 'Server=' + $canalInstanciaSql + ';Database=SistemaContableDb;Trusted_Connection=True;TrustServerCertificate=True'
Write-Host 'Conexion SQL detectada. Iniciando API en http://localhost:5036'
Push-Location -LiteralPath $rutaProyectoApi
try {
    . (Join-Path $PSScriptRoot 'tools\Versiones-Kensei.ps1')
    $activa=Get-EstadoVersionKensei
    if($activa){
        $id=Split-Path -Leaf $activa;Test-VersionKensei $id|Out-Null
        $env:ASPNETCORE_URLS='http://localhost:5036'
        $env:Fel__DirectorioConfiguracion=Join-Path $rutaProyectoApi 'App_Data\fel'
        & dotnet (Join-Path $activa 'API\SistemaContable.Api.dll') --contentRoot (Join-Path $activa 'API')
    }else{ & dotnet run --launch-profile http }
    if ($LASTEXITCODE -ne 0) { throw 'El API no pudo iniciarse. Revisa el mensaje anterior.' }
} finally { Pop-Location }

