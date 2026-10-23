param([string]$Modulo='', [string]$Nombre='', [string]$EmpresaId='', [ValidateSet('','Vertical','Horizontal')][string]$Orientacion='', [switch]$Validar)
$ErrorActionPreference='Stop'
$raiz=Split-Path -Parent $MyInvocation.MyCommand.Path
$reportes=Join-Path $raiz 'Reportes'
function Elegir($items,[string]$mensaje){
 if($items.Count -eq 0){throw 'No hay opciones disponibles.'}
 if($items.Count -eq 1){return $items[0]}
 for($i=0;$i -lt $items.Count;$i++){Write-Host "$($i+1). $($items[$i].Name)"}
 $numeroOpcion=0
 if(![int]::TryParse((Read-Host $mensaje),[ref]$numeroOpcion) -or $numeroOpcion -lt 1 -or $numeroOpcion -gt $items.Count){throw 'Seleccion no valida.'}
 return $items[$numeroOpcion-1]
}
$empresas=@(Get-ChildItem -LiteralPath (Join-Path $reportes 'Empresas') -Directory | Where-Object {Test-Path -LiteralPath (Join-Path $_.FullName 'Empresa.json')})
if($EmpresaId){
 $idElegido=[guid]::Parse($EmpresaId)
 $empresas=@($empresas|Where-Object{[guid](Get-Content -LiteralPath (Join-Path $_.FullName 'Empresa.json') -Raw -Encoding UTF8|ConvertFrom-Json).Id -eq $idElegido})
 if($empresas.Count -ne 1){throw 'No existe una carpeta unica de esa empresa.'}
}
$empresa=Elegir $empresas 'Selecciona la empresa'
$modulos=@('Educacion','Consultas','Ventas','Compras','Inventarios','Contabilidad','Produccion','ActivosFijos','Agenda','ClientesProveedores','FEL','Administracion','Recursos Humanos')
if(!$Modulo){$Modulo=(Elegir @($modulos|ForEach-Object{[pscustomobject]@{Name=$_}}) 'Selecciona el modulo').Name}
if($Modulo -notin $modulos){throw 'Modulo no valido.'}
if(!$Nombre){$Nombre=Read-Host 'Nombre del archivo sin extension (por ejemplo VentasPorArticulo)'}
if($Nombre -notmatch '^[A-Za-z][A-Za-z0-9_-]{0,63}$' -or $Nombre -match '^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$'){throw 'Usa un nombre que empiece con una letra, sin espacios ni caracteres especiales.'}
if(!$Orientacion){$Orientacion=(Elegir @([pscustomobject]@{Name='Vertical'},[pscustomobject]@{Name='Horizontal'}) 'Selecciona la orientacion').Name}
$base=Join-Path $reportes ('Plantillas\Base'+$Orientacion+'.frx')
$destino=Join-Path $empresa.FullName ($Modulo+'\'+$Nombre+'.frx')
if(!(Test-Path -LiteralPath $base)){throw 'No se encuentra la plantilla base.'}
if(Test-Path -LiteralPath $destino){throw 'Ya existe ese formato. Abre el archivo existente o usa otro nombre.'}
if($Validar){return [pscustomobject]@{Empresa=$empresa.Name;Modulo=$Modulo;Base=$base;ArchivoNuevo=$destino}}
New-Item -ItemType Directory -Path (Split-Path -Parent $destino) -Force|Out-Null
Copy-Item -LiteralPath $base -Destination $destino
Write-Host "Formato creado en $destino"
Write-Host 'Agrega tu consulta SQL y guarda con Ctrl+S. Publicarlo en KENSEI requiere registrar su origen y permisos.'
& (Join-Path $raiz 'Editar-Reporte.ps1') -Modulo $Modulo -Formato $Nombre -EmpresaId ([string](Get-Content -LiteralPath (Join-Path $empresa.FullName 'Empresa.json') -Raw -Encoding UTF8|ConvertFrom-Json).Id)

