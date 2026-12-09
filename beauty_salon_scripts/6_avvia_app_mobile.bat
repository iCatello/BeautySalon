@echo off
setlocal
title Beauty Salon - App mobile

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0avvia_app_mobile.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
