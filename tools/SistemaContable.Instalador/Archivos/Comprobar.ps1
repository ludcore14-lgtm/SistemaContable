$ErrorActionPreference='Stop'
function Test-Paquete([string]$Raiz){
 $m=Get-Content -LiteralPath (Join-Path $Raiz 'Manifest.json') -Raw | ConvertFrom-Json
 $base=[IO.Path]::GetFullPath($Raiz).TrimEnd('\')+'\'
 foreach($f in $m.Archivos){
  $ruta=[IO.Path]::GetFullPath((Join-Path $Raiz $f.Ruta))
  if(!$ruta.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $ruta -PathType Leaf)){throw 'El paquete esta incompleto.'}
  if((Get-FileHash -LiteralPath $ruta -Algorithm SHA256).Hash -ne $f.Sha256){throw ('Archivo alterado: '+$f.Ruta)}
 }
}
function Test-SqlExpressKensei([string]$Servidor){
 try{
  $cadena='Server='+$Servidor+';Database=master;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5'
  $conexion=New-Object System.Data.SqlClient.SqlConnection $cadena
  try{$conexion.Open();$cmd=$conexion.CreateCommand();$cmd.CommandText='SELECT 1';[void]$cmd.ExecuteScalar()}finally{$conexion.Dispose()}
  return $true
 }catch{return $false}
}
