@echo off
setlocal enabledelayedexpansion
title Beauty Salon - Pulizia Podman Compose

echo ========================================================
echo   BEAUTY SALON - Pulizia Risorse Podman Compose
echo ========================================================
echo.

cd /d "%~dp0\.."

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
        echo [ERRORE] Nessun comando compose trovato.
        echo Assicurati che Podman o Docker siano installati e presenti nel PATH.
        pause
        exit /b 1
    )
)

echo [INFO] Rilevato comando: %COMPOSE_CMD%
echo.
set /p REMOVE_VOLUMES="Vuoi rimuovere anche i volumi persistenti del database? [s/N]: "

if /i "%REMOVE_VOLUMES%"=="s" (
    echo.
    echo [INFO] Arresto e rimozione di container, reti e volumi...
    %COMPOSE_CMD% -f docker-compose.yml down -v --remove-orphans
) else (
    echo.
    echo [INFO] Arresto e rimozione di container e reti [dati DB preservati]...
    %COMPOSE_CMD% -f docker-compose.yml down --remove-orphans
)

echo.
echo ========================================================
echo   Pulizia completata con successo!
echo ========================================================
echo.
pause
