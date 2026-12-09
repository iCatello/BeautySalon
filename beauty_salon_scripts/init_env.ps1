<#
 Genera il file .env nella root del progetto con segreti casuali
 (password database e segreto dei token API) e l'email del primo amministratore.

 Esempio:  .\init_env.ps1 -AdminEmail mia.email@gmail.com
#>
param(
    [string]$AdminEmail,
    [switch]$Force,
    # Usato da primo_avvio.ps1: nasconde i "prossimi passi" perche' li esegue lo script stesso
    [switch]$Quiet
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$envPath = Join-Path $root ".env"

if ((Test-Path $envPath) -and -not $Force) {
    Write-Host "[INFO] .env esiste gia': nessuna modifica (usa -Force per rigenerarlo)." -ForegroundColor Yellow
    exit 0
}

if (-not $AdminEmail) { $AdminEmail = Read-Host "Email dell'account Google del primo amministratore" }
$AdminEmail = "$AdminEmail".Trim()
if ($AdminEmail -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') {
    Write-Host "[ERRORE] Email non valida: $AdminEmail" -ForegroundColor Red
    exit 1
}

function New-RandomSecret([int]$Length) {
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $result = ""
    while ($result.Length -lt $Length) {
        $bytes = New-Object byte[] 48
        $rng.GetBytes($bytes)
        $result += ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', '')
    }
    return $result.Substring(0, $Length)
}

$dbPassword = New-RandomSecret 32
$jwtSecret  = New-RandomSecret 64

$lines = @(
    "# Generato da init_env.ps1 - NON committare questo file",
    "POSTGRES_PASSWORD=$dbPassword",
    "JWT_SECRET=$jwtSecret",
    "ADMIN_EMAIL=$($AdminEmail.Trim().ToLower())",
    "FRONTEND_URL=http://localhost:3000",
    "ASPNETCORE_ENVIRONMENT=Development"
)
Set-Content -Path $envPath -Value $lines -Encoding ascii

Write-Host "[OK] Creato $envPath" -ForegroundColor Green
if ($Quiet) { exit 0 }
Write-Host ""
Write-Host "Prossimi passi:" -ForegroundColor Cyan
Write-Host "  1. In frontend-web\.env.local servono AUTH_SECRET, AUTH_GOOGLE_ID, AUTH_GOOGLE_SECRET (vedi .env.local.example)."
Write-Host "  2. Avvia lo stack con 1_start_podman_compose.bat"
Write-Host "  3. Accedi dal browser con l'account Google ${AdminEmail}: avrai il ruolo Admin."
Write-Host ""
Write-Host "ATTENZIONE: se il database esisteva gia' (volume creato con la vecchia password)," -ForegroundColor Yellow
Write-Host "la nuova password NON viene applicata automaticamente. Opzioni:" -ForegroundColor Yellow
Write-Host "  - dati di prova: 3_cleanup_compose.bat e rispondi si' alla pulizia dei dati (ricrea il DB)"
Write-Host "  - dati da mantenere: podman exec -it beauty-salon-db psql -U salon_user -d salon_db -c ""ALTER USER salon_user PASSWORD '<nuova password>';"""
