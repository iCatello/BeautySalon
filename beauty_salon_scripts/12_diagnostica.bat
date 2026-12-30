@echo off
setlocal
title Beauty Salon - Diagnostica

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0diagnostica.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
