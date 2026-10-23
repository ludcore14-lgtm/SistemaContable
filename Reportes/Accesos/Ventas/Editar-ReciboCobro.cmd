@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\..\Editar-Reporte.ps1" -Modulo "Ventas" -Formato "ReciboCobro"
if errorlevel 1 pause
