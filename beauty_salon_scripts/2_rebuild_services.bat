@echo off
setlocal enabledelayedexpansion
title Beauty Salon - Rebuild Frontend e Backend

echo ========================================================
echo   BEAUTY SALON - Rebuild Frontend e Backend
echo ========================================================
echo.

cd /d "%~dp0\.."

if not exist ".env" (
    echo [ERRORE] File .env mancante nella root del progetto.
    echo Esegui prima beauty_salon_scripts\0_init_env.bat per generare i segreti.
    pause
    exit /b 1
)
if not exist "frontend-web\.env.local" (
    echo [ERRORE] File frontend-web\.env.local mancante.
    echo Copia frontend-web\.env.local.example e compila AUTH_SECRET, AUTH_GOOGLE_ID, AUTH_GOOGLE_SECRET.
    pause
    exit /b 1
)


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
echo [INFO] Avvio rebuild senza cache per i servizi backend e frontend...
echo.

%COMPOSE_CMD% -f docker-compose.yml build --no-cache backend frontend

if %ERRORLEVEL% neq 0 (
    echo.
    echo [ERRORE] Errore durante la compilazione delle immagini dei container.
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo [INFO] Riavvio dei container aggiornati...
%COMPOSE_CMD% -f docker-compose.yml up -d --force-recreate backend frontend

echo.
echo ========================================================
echo   Rebuild completato con successo!
echo   I container backend e frontend sono stati aggiornati.
echo ========================================================
echo.
pause
