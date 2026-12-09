<#
 Concede il ruolo Admin a un account Google (lo crea se non esiste).
 Usa il container PostgreSQL gia' avviato (default: beauty-salon-db).

 Esempio:  .\grant_admin.ps1 -Email mia.email@gmail.com
#>
param(
    [Parameter(Mandatory = $true)][string]$Email,
    [string]$Container = "beauty-salon-db"
)

$ErrorActionPreference = "Stop"
$Email = $Email.Trim()

if ($Email -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') {
    Write-Host "[ERRORE] Email non valida: $Email" -ForegroundColor Red
    exit 1
}

$engine = $null
foreach ($candidate in @("podman", "docker")) {
    if (Get-Command $candidate -ErrorAction SilentlyContinue) { $engine = $candidate; break }
}
if (-not $engine) {
    Write-Host "[ERRORE] Ne' podman ne' docker trovati nel PATH." -ForegroundColor Red
    exit 1
}

$sqlFile = Join-Path $PSScriptRoot "sql\grant_admin.sql"
Write-Host "[INFO] Concedo il ruolo Admin a $Email usando $engine ($Container)..."

Get-Content -Raw -Path $sqlFile | & $engine exec -i $Container psql -U salon_user -d salon_db -v "email=$Email" -f -
if ($LASTEXITCODE -ne 0) {
    Write-Host "[ERRORE] Operazione non riuscita. Il container e' avviato e le migrazioni sono state applicate (avvia prima il backend)?" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "[OK] Fatto. Esci e rientra nell'app con l'account Google $Email per ottenere i permessi." -ForegroundColor Green
