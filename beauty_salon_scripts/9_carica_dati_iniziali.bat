@echo off
setlocal
title Beauty Salon - Carica i dati iniziali

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0carica_dati_iniziali.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
