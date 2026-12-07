$ErrorActionPreference='Stop'
try {
 $texto=Read-Host 'Escribe la IP fija o reservada del servidor KENSEI'
 $ip=$null
 if(![Net.IPAddress]::TryParse($texto,[ref]$ip) -or $ip.AddressFamily -ne [Net.Sockets.AddressFamily]::InterNetwork -or [Net.IPAddress]::IsLoopback($ip) -or $ip.Equals([Net.IPAddress]::Any)){
  throw 'Escribe una dirección IPv4 válida de la red local, por ejemplo 192.168.0.32.'
 }
 $hosts=Join-Path $env:SystemRoot 'System32\drivers\etc\hosts'
 $lineas=@(Get-Content -LiteralPath $hosts)
 $actualizado=$false
 $nuevas=New-Object 'System.Collections.Generic.List[string]'
 foreach($linea in $lineas){
  if($linea.TrimStart().StartsWith('#')){$nuevas.Add($linea);continue}
  $partes=@($linea.Trim() -split '\s+')
  if($partes.Count -lt 2){$nuevas.Add($linea);continue}
  $nombres=@($partes | Select-Object -Skip 1 | Where-Object {$_ -notmatch '^#'})
  if($nombres -contains 'kenseierp'){
   if($partes[0] -eq $ip.ToString()){$actualizado=$true;$nuevas.Add($linea);continue}
   $restantes=@($nombres | Where-Object {$_ -ne 'kenseierp'})
   if($restantes.Count){$nuevas.Add(($partes[0]+"`t"+($restantes -join ' ')))}
   $actualizado=$false
   continue
  }
  $nuevas.Add($linea)
 }
 if(!$actualizado){$nuevas.Add($ip.ToString()+"`tkenseierp");Set-Content -LiteralPath $hosts -Value $nuevas -Encoding Default}
 ipconfig.exe /flushdns | Out-Null
 Write-Host ('Listo. Abre http://kenseierp/ (servidor '+$ip.ToString()+').') -ForegroundColor Green
} catch {
 Write-Host $_.Exception.Message -ForegroundColor Red
 exit 1
}
