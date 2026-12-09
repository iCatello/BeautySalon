# Ferma i servizi mantenendo container e dati (si riavviano con 1_start_podman_compose.bat).
. "$PSScriptRoot\lib.ps1"
Set-Location (Get-ProjectRoot)

$compose = Get-ComposeCommand
if (-not $compose) { Stop-WithError "Nessun 'compose' trovato (Podman o Docker)." }

Write-Info "Arresto dei servizi (i dati del database restano)..."
$code = Invoke-Compose $compose @('stop')
if ($code -ne 0) { Stop-WithError "Arresto non riuscito (codice $code)." }
Write-Ok "Servizi fermati. Per riavviarli: 1_start_podman_compose.bat"
exit 0
