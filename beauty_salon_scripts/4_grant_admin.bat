@echo off
setlocal
title Beauty Salon - Concedi ruolo Admin

echo ========================================================
echo   BEAUTY SALON - Primo accesso come Amministratore
echo ========================================================
echo.
echo Serve l'email dell'account GOOGLE con cui effettuerai il login.
echo.

set "ADMIN_MAIL=%~1"
if "%ADMIN_MAIL%"=="" set /p ADMIN_MAIL=Email amministratore: 

if "%ADMIN_MAIL%"=="" (
    echo [ERRORE] Email non inserita.
    pause
    exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0grant_admin.ps1" -Email "%ADMIN_MAIL%"
set RC=%ERRORLEVEL%
echo.
pause
exit /b %RC%
