param([switch]$Aplicar)
$ErrorActionPreference='Stop'
$raizBackend=[IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\backend'))
$carpetasTemporales=@()
foreach($proyectoTemporal in Get-ChildItem -LiteralPath $raizBackend -Directory){
 if($proyectoTemporal.Name -notmatch '^SistemaContable\.[A-Za-z]+Tests$'){continue}
 foreach($subcarpetaTemporal in @('bin','obj')){
  $destinoTemporal=[IO.Path]::GetFullPath((Join-Path $proyectoTemporal.FullName $subcarpetaTemporal))
  if(!$destinoTemporal.StartsWith($raizBackend+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Ruta fuera de backend.'}
  if(Test-Path -LiteralPath $destinoTemporal){
   if((Get-Item -LiteralPath $destinoTemporal).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Se encontró un enlace; no se elimina.'}
   $carpetasTemporales+=$destinoTemporal
  }
 }
}
$carpetasTemporales | ForEach-Object {Write-Output $_}
if(!$Aplicar){Write-Host 'Solo revisión. Para borrar únicamente estos compilados utiliza -Aplicar.';return}
$procesosPruebaActivos=@(Get-CimInstance Win32_Process | Where-Object {($_.Name -eq 'dotnet.exe' -or $_.Name -like 'SistemaContable.*Tests.exe') -and $_.CommandLine -and $_.CommandLine.Contains($raizBackend) -and $_.CommandLine -match 'SistemaContable\.[A-Za-z]+Tests'})
if($procesosPruebaActivos.Count){throw 'Hay pruebas ejecutándose desde backend. Termínalas antes de limpiar.'}
foreach($destinoTemporal in $carpetasTemporales){Remove-Item -LiteralPath $destinoTemporal -Recurse -Force}
Write-Host "Limpieza terminada: $($carpetasTemporales.Count) carpetas generadas. Se conservan código, API, base de datos y reportes."
