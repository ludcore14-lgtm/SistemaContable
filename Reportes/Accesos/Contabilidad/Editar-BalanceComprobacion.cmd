@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\..\Editar-Reporte.ps1" -Modulo "Contabilidad" -Formato "BalanceComprobacion"
if errorlevel 1 pause
