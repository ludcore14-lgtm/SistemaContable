@echo off
setlocal
fltmc >nul 2>&1
if errorlevel 1 (
  powershell.exe -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
  exit /b
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Configurar-Nombre-Kensei.ps1"
if errorlevel 1 echo No se pudo configurar el nombre local de KENSEI.
pause
