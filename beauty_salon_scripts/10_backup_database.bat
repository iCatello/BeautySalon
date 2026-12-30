@echo off
setlocal
title Beauty Salon - Backup del database

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0backup_database.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
