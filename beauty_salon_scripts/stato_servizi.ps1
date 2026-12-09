# Mostra lo stato di container, API e sito.
. "$PSScriptRoot\lib.ps1"
Set-Location (Get-ProjectRoot)

Write-Host "========================================================"
Write-Host "  BEAUTY SALON - Stato dei servizi"
Write-Host "========================================================"

$compose = Get-ComposeCommand
if (-not $compose) { Stop-WithError "Nessun 'compose' trovato (Podman o Docker)." }

Write-Step "Container"
[void](Invoke-Compose $compose @('ps'))

Write-Step "Risposta dei servizi"
function Test-Url([string]$Name, [string]$Url) {
    try {
        $r = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5
        if ($r.StatusCode -eq 200) { Write-Host ("  [OK]      {0,-8} {1}" -f $Name, $Url) -ForegroundColor Green; return $true }
    } catch { }
    Write-Host ("  [NON OK]  {0,-8} {1}" -f $Name, $Url) -ForegroundColor Red
    return $false
}
$a = Test-Url "API" "http://localhost:8085/api/health"
$w = Test-Url "Sito" "http://localhost:3000/login"

if (-not ($a -and $w)) {
    Write-Host ""
    Write-Host "Qualcosa non risponde. Avvia con 1_start_podman_compose.bat oppure guarda i registri:" -ForegroundColor Yellow
    Write-Host "  $($compose.Exe) $($compose.Prefix -join ' ') logs --tail 50 backend"
    exit 1
}
exit 0
