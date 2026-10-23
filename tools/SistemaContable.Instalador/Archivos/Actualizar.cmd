@echo off
set /p "destino=Carpeta donde esta instalado KENSEI: "
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Actualizar.ps1" -Destino "%destino%"
pause
