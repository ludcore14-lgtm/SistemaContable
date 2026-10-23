@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Proyectos\SistemaContable\Crear-Reporte.ps1" %*
if errorlevel 1 pause
