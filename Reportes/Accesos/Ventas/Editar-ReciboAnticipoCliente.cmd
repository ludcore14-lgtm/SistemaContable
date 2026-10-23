@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\..\Editar-Reporte.ps1" -Modulo "Ventas" -Formato "ReciboAnticipoCliente"
if errorlevel 1 pause
