@echo off
cd /d "%~dp0"
pwsh.exe -NoProfile -File "%~dp0scripts\build.ps1"
exit /b %errorlevel%

