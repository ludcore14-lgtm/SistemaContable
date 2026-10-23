$ErrorActionPreference='Stop'
$raiz='C:\Proyectos\SistemaContable'
. (Join-Path $raiz 'tools/Versiones-Kensei.ps1')
$mutex=New-Object Threading.Mutex($false,'Local\KenseiRespaldoDiario')
if(!$mutex.WaitOne(0)){throw 'Ya hay un respaldo en proceso.'}
try{
 try{Set-ConexionVersionKensei}catch{
  $sql=Get-Command SqlLocalDB.exe -ErrorAction Stop
  & $sql.Source start MSSQLLocalDB|Out-Null
  if($LASTEXITCODE -ne 0){throw 'No se pudo iniciar SQL LocalDB para el respaldo.'}
  Set-ConexionVersionKensei
 }
 Invoke-HerramientaVersionKensei -Argumentos @('crear',(Join-Path $raiz 'Reportes'),(Join-Path $raiz 'Respaldos'))|Write-Output
 $archivo=Get-ChildItem (Join-Path $raiz 'Respaldos') -Filter 'KENSEI_*.zip'|Sort-Object LastWriteTimeUtc -Descending|Select-Object -First 1
 if(!$archivo){throw 'No se encontro el respaldo generado.'}
 @{FechaUtc=[DateTime]::UtcNow.ToString('o');Archivo=$archivo.Name;CopiaExterna=$false}|ConvertTo-Json|Set-Content (Join-Path $PSScriptRoot 'Ultimo-respaldo.json') -Encoding UTF8
 Write-Output 'Copia local verificada. Destino externo pendiente de autorizacion.'
}finally{$env:ConnectionStrings__DefaultConnection=$null;$mutex.ReleaseMutex();$mutex.Dispose()}