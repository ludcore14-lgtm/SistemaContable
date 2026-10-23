@echo off
powershell.exe -NoProfile -Command "Start-Process powershell.exe -Verb RunAs -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','C:\Proyectos\SistemaContable\Habilitar-Firewall-Nexora.ps1'"
