@echo off
chcp 65001 >nul
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Proyectos\SistemaContable\Guardar-Version.ps1"
pause
