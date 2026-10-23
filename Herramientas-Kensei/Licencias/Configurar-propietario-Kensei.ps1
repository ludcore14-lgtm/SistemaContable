$ErrorActionPreference='Stop'
try {
 $raiz='C:\Proyectos\SistemaContable'
 . (Join-Path $raiz 'tools\Versiones-Kensei.ps1')
 Set-ConexionVersionKensei
 Write-Host 'CONFIGURAR PROPIETARIO KENSEI'
 Write-Host 'Esta cuenta puede entrar en todas las empresas y atender soporte. No consume cupo.'
 Write-Host 'La clave se guarda como hash en la base local y no se envia al chat.'
 $clave=Read-Host 'Nueva clave de kensei (12 caracteres, mayuscula, minuscula, numero y simbolo)' -AsSecureString
 $confirmacion=Read-Host 'Repite la clave' -AsSecureString
 $a=[Net.NetworkCredential]::new('',$clave).Password;$b=[Net.NetworkCredential]::new('',$confirmacion).Password
 if($a -cne $b){throw 'Las claves no coinciden.'}
 $datos=@{Usuario='kensei';Password=$a}|ConvertTo-Json -Compress
 try {$encoding=$OutputEncoding;$OutputEncoding=New-Object Text.UTF8Encoding($false);$datos| & dotnet (Join-Path $raiz 'backend\Kensei.Propietario\bin\Debug\net10.0\Kensei.Propietario.dll')}finally{$OutputEncoding=$encoding;$a=$null;$b=$null;$datos=$null;$clave.Dispose();$confirmacion.Dispose();$env:ConnectionStrings__DefaultConnection=$null}
 if($LASTEXITCODE -ne 0){throw 'La cuenta no se configuro. Revisa el mensaje anterior.'}
}catch{Write-Host $_.Exception.Message -ForegroundColor Red}
Read-Host 'Pulsa Enter para cerrar'