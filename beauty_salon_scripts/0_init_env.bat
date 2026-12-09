@echo off
setlocal
title Beauty Salon - Genera file .env

echo ========================================================
echo   BEAUTY SALON - Generazione segreti e file .env
echo ========================================================
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0init_env.ps1" %*
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
