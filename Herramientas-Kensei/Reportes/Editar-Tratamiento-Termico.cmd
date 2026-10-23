@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Proyectos\SistemaContable\Editar-Reporte.ps1" -Modulo Consultas -Formato TratamientoTermico %*
pause