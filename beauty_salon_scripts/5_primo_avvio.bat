@echo off
setlocal
title Beauty Salon - Primo avvio guidato

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0primo_avvio.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
