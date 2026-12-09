@echo off
setlocal
title Beauty Salon - Stato dei servizi

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0stato_servizi.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
