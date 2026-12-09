@echo off
setlocal
title Beauty Salon - Ferma i servizi

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ferma_servizi.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
