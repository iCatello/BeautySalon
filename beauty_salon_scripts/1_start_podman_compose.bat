@echo off
setlocal enabledelayedexpansion
title Beauty Salon - Avvio Podman Compose

echo ========================================================
echo   BEAUTY SALON - Generazione ed Avvio Podman Compose
echo ========================================================
echo.

:: Posizionamento nella root del progetto (cartella padre di beauty_salon_scripts)
cd /d "%~dp0\.."

:: Verifica comando compose disponibile (podman compose o podman-compose)
set COMPOSE_CMD=
where podman >nul 2>nul
if %ERRORLEVEL% equ 0 (
    podman compose version >nul 2>nul
    if !ERRORLEVEL! equ 0 (
        set COMPOSE_CMD=podman compose
    ) else (
        where podman-compose >nul 2>nul
        if !ERRORLEVEL! equ 0 (
            set COMPOSE_CMD=podman-compose
        )
    )
)

if "%COMPOSE_CMD%"=="" (
    where docker >nul 2>nul
    if %ERRORLEVEL% equ 0 (
        echo [INFO] Podman compose non rilevato, fallback su docker compose...
        set COMPOSE_CMD=docker compose
    ) else (
        echo [ERRORE] Nessun comando compose trovato (podman compose / podman-compose / docker compose).
        echo Assicurati che Podman sia installato e presente nel PATH.
        pause
        exit /b 1
    )
)

echo [1/2] Rilevato comando: %COMPOSE_CMD%
echo [2/2] Avvio dei container (Database PostgreSQL, Backend API, Frontend Web)...
echo.

%COMPOSE_CMD% -f docker-compose.yml up -d

if %ERRORLEVEL% neq 0 (
    echo.
    echo [ERRORE] Si e verificato un errore durante l'avvio con %COMPOSE_CMD%.
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo ========================================================
echo   Servizi avviati con successo!
echo   - Frontend: http://localhost:3000
echo   - Backend API: http://localhost:8085
echo   - Swagger API: http://localhost:8085/swagger
echo   - PostgreSQL: localhost:5432 (DB: salon_db)
echo ========================================================
echo.
pause
