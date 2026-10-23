param([string]$EmpresaId="",[switch]$SoloDiseno,[switch]$Validar)
& (Join-Path $PSScriptRoot "Editar-Reporte.ps1") -Modulo Consultas -Formato Recetario -EmpresaId $EmpresaId -SoloDiseno:$SoloDiseno -Validar:$Validar
