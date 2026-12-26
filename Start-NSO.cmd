@echo off
powershell.exe -NoProfile -File "%~dp0Start-NSO.ps1"
if errorlevel 1 pause
