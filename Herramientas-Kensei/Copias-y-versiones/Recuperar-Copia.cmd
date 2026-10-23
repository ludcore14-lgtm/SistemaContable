@echo off
chcp 65001 >nul
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Proyectos\SistemaContable\Recuperar-Copia.ps1"
pause
