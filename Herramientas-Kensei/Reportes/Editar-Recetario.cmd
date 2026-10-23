@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Proyectos\SistemaContable\Editar-Recetario.ps1"
if errorlevel 1 pause
