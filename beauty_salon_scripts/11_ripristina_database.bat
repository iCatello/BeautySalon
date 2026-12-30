@echo off
setlocal
title Beauty Salon - Ripristina il database

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ripristina_database.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
