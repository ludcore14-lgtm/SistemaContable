@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\..\Editar-Reporte.ps1" -Modulo "Inventarios" -Formato "Kardex"
if errorlevel 1 pause
