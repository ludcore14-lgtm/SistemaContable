param([string]$Destino=(Join-Path $env:LOCALAPPDATA 'KENSEI'),[string]$Empresa,[string]$Usuario='kensei',[Security.SecureString]$Password,[string]$ServidorSql='.\SQLEXPRESS',[int]$Puerto=8080,[int]$PuertoApi=5036,[switch]$SinAccesos,[switch]$NoIniciar)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Comprobar.ps1')
try {
 if(![Environment]::Is64BitOperatingSystem){throw 'Este paquete requiere Windows de 64 bits.'}
 if($Puerto -lt 1024 -or $Puerto -gt 65535 -or $PuertoApi -lt 1024 -or $PuertoApi -gt 65535 -or $Puerto -eq $PuertoApi){throw 'Puertos no validos.'}
 Test-Paquete $PSScriptRoot
 $Destino=[IO.Path]::GetFullPath($Destino)
 if(Test-Path -LiteralPath $Destino){throw 'La carpeta de destino ya existe. No se reemplazo. Selecciona una carpeta nueva o pide asistencia para actualizar.'}
 foreach($p in @($Puerto,$PuertoApi)){if(Get-NetTCPConnection -State Listen -LocalPort $p -ErrorAction SilentlyContinue){throw "El puerto $p esta ocupado. Cierra otra instalacion o utiliza otros puertos."}}
 if(!(Test-SqlExpressKensei $ServidorSql)){throw "No se encontro SQL Server Express en $ServidorSql o tu cuenta no tiene acceso. Instala SQL Server Express (motor de base de datos) con la instancia SQLEXPRESS y vuelve a ejecutar este instalador."}
 Write-Host 'KENSEI - Instalacion nueva, sin datos de otras empresas.'
 if(!$Empresa){$Empresa=Read-Host 'Nombre de tu empresa'}
 if($Usuario -ne 'kensei'){throw 'La instalación inicial utiliza únicamente al propietario kensei.'}
 if(!$Empresa.Trim()){throw 'Escribe el nombre de la empresa.'}
 if(!$Password){$Password=Read-Host 'Clave privada del propietario kensei (12 caracteres, mayuscula, minuscula, numero y simbolo)' -AsSecureString; $otra=Read-Host 'Repite la clave' -AsSecureString; $a=[Net.NetworkCredential]::new('',$Password).Password;$b=[Net.NetworkCredential]::new('',$otra).Password;if($a -cne $b){throw 'Las claves no coinciden.'};$a=$null;$b=$null}
 New-Item -ItemType Directory -Path $Destino | Out-Null
 foreach($nombre in @('API','Web','Inicializador','Runtime','Reportes','Recuperacion')){Copy-Item -LiteralPath (Join-Path $PSScriptRoot $nombre) -Destination (Join-Path $Destino $nombre) -Recurse}
 foreach($nombre in @('Iniciar.cmd','Iniciar.ps1','Comprobar.ps1','Detener.cmd','Detener.ps1','LEEME.txt','Version.json')){Copy-Item -LiteralPath (Join-Path $PSScriptRoot $nombre) -Destination $Destino}
 New-Item -ItemType Directory -Path (Join-Path $Destino 'Logs'),(Join-Path $Destino 'Respaldos') | Out-Null
 $base='KENSEI_'+[guid]::NewGuid().ToString('N').Substring(0,16)
 $datos=@{Server=$ServidorSql;Database=$base;Empresa=$Empresa;Usuario=$Usuario;Password=[Net.NetworkCredential]::new('',$Password).Password}|ConvertTo-Json -Compress
 $encodingAnterior=$OutputEncoding
 try{$OutputEncoding=New-Object Text.UTF8Encoding($false);$datos | & (Join-Path $Destino 'Inicializador\Inicializador.exe') *> (Join-Path $Destino 'Logs\instalacion.log')}finally{$OutputEncoding=$encodingAnterior}
 $codigo=$LASTEXITCODE;$datos=$null;$Password=$null
 if($codigo -ne 0){throw 'No se pudo inicializar la base. Revisa Logs\instalacion.log. La instalacion anterior permanece intacta.'}
 $random=New-Object byte[] 64;$rng=[Security.Cryptography.RandomNumberGenerator]::Create();try{$rng.GetBytes($random)}finally{$rng.Dispose()}
 $clave=ConvertTo-SecureString ([Convert]::ToBase64String($random)) -AsPlainText -Force
 @{Base=$base;ServidorSql=$ServidorSql;Puerto=$Puerto;PuertoApi=$PuertoApi;JwtProtegido=(ConvertFrom-SecureString $clave);UsuarioWindows=[Security.Principal.WindowsIdentity]::GetCurrent().Name;FechaUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json | Set-Content -LiteralPath (Join-Path $Destino 'Configuracion.json') -Encoding UTF8
 if(!$SinAccesos){
  $shell=New-Object -ComObject WScript.Shell
  foreach($dir in @([Environment]::GetFolderPath('Desktop'),[Environment]::GetFolderPath('Startup'))){$link=$shell.CreateShortcut((Join-Path $dir 'KENSEI.lnk'));$link.TargetPath=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe';$link.Arguments='-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "'+(Join-Path $Destino 'Iniciar.ps1')+'"'+$(if($dir -eq [Environment]::GetFolderPath('Startup')){' -SinNavegador'}else{''});$link.WorkingDirectory=$Destino;$link.Save()}
 }
 Write-Host "Instalacion terminada en $Destino. Usuario: $Usuario"
 Write-Host 'Configura NIT, regimen fiscal y parametros antes de registrar operaciones.'
 if(!$NoIniciar){& (Join-Path $Destino 'Iniciar.ps1')}
} catch {Write-Host $_.Exception.Message -ForegroundColor Red;exit 1}
