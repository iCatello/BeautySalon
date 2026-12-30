<#
 Ripristina il database da un backup (.sql). ATTENZIONE: sostituisce TUTTI i dati attuali.
 Prima di ripristinare crea in automatico un backup dello stato attuale ("prima_ripristino_...").

 Esempi:  .\ripristina_database.ps1                       (mostra l'elenco e fa scegliere)
          .\ripristina_database.ps1 -Ultimo
          .\ripristina_database.ps1 -File backup\salon_db_20270105_120000.sql
#>
param(
    [string]$File,
    [switch]$Ultimo,
    [switch]$Yes,
    [string]$Cartella,
    [string]$Container = "beauty-salon-db"
)

. "$PSScriptRoot\lib.ps1"
$root = Get-ProjectRoot
Set-Location $root
if (-not $Cartella) { $Cartella = Join-Path $root "backup" }

$compose = Get-ComposeCommand
if (-not $compose) { Stop-WithError "Nessun 'compose' trovato (Podman o Docker)." }
$engine = $compose.Engine
if (-not (Test-EngineRunning $compose)) { Stop-WithError "$engine non risponde. Avvialo e riprova." }
$running = @(& $engine ps --format "{{.Names}}")
if ($running -notcontains $Container) { Stop-WithError "Il container '$Container' non e' in esecuzione: avvia prima i servizi (1_start_podman_compose.bat)." }

# --- quale backup
if (-not $File) {
    $list = @(Get-ChildItem -Path $Cartella -Filter "*.sql" -File -ErrorAction SilentlyContinue | Sort-Object Name -Descending)
    if ($list.Count -eq 0) { Stop-WithError "Nessun backup trovato in $Cartella." }
    if ($Ultimo) { $File = $list[0].FullName }
    else {
        Write-Host "Backup disponibili:"
        for ($i = 0; $i -lt [Math]::Min(15, $list.Count); $i++) { Write-Host ("  {0,2}) {1}   {2} KB" -f ($i + 1), $list[$i].Name, [Math]::Round($list[$i].Length / 1KB, 1)) }
        $choice = Read-Host "Quale ripristinare? [1-$([Math]::Min(15, $list.Count))]"
        if ($choice -notmatch '^\d+$' -or [int]$choice -lt 1 -or [int]$choice -gt [Math]::Min(15, $list.Count)) { Stop-WithError "Scelta non valida." }
        $File = $list[[int]$choice - 1].FullName
    }
}
if (-not (Test-Path $File)) { Stop-WithError "File non trovato: $File" }
$File = (Resolve-Path $File).Path
$head = (Get-Content -Path $File -TotalCount 15) -join "`n"
if ($head -notmatch 'PostgreSQL database dump') { Stop-WithError "'$File' non sembra un backup di PostgreSQL: non lo ripristino." }

Write-Warn "Questa operazione SOSTITUISCE tutti i dati attuali con quelli del backup:"
Write-Host "  $File"
if (-not $Yes) {
    $answer = Read-Host "Per confermare scrivi RIPRISTINA"
    if ($answer -cne 'RIPRISTINA') { Write-Host "Annullato: nessuna modifica."; exit 0 }
}

# --- rete di sicurezza: backup dello stato attuale
Write-Step "[1/4] Backup di sicurezza dello stato attuale"
& "$PSScriptRoot\backup_database.ps1" -Cartella $Cartella -Container $Container -Prefisso "prima_ripristino" -Mantieni 10
if ($LASTEXITCODE -ne 0) { Stop-WithError "Backup di sicurezza non riuscito: ripristino annullato, i dati non sono stati toccati." }

# --- fermo le applicazioni per evitare scritture durante il ripristino
Write-Step "[2/4] Arresto di API e sito"
[void](Invoke-Compose $compose @('stop', 'backend', 'frontend'))

Write-Step "[3/4] Ripristino del database"
& $engine cp $File "${Container}:/tmp/ripristino.sql"
if ($LASTEXITCODE -ne 0) { Stop-WithError "Copia del file nel container non riuscita." }
& $engine exec $Container psql -U salon_user -d salon_db -v ON_ERROR_STOP=1 -q -f /tmp/ripristino.sql
$restoreCode = $LASTEXITCODE
& $engine exec $Container rm -f /tmp/ripristino.sql | Out-Null
if ($restoreCode -ne 0) {
    Write-Host "[ERRORE] Il ripristino si e' interrotto (codice $restoreCode): il database potrebbe essere in uno stato incompleto." -ForegroundColor Red
    Write-Host "Per tornare allo stato precedente ripristina il file 'prima_ripristino_...' nella cartella $Cartella." -ForegroundColor Red
    exit 1
}
Write-Ok "Dati ripristinati"

Write-Step "[4/4] Riavvio di API e sito"
[void](Invoke-Compose $compose @('start', 'backend', 'frontend'))
if (Wait-Http "http://localhost:8085/api/health" 120) { Write-Ok "API di nuovo attiva" } else { Write-Warn "L'API non risponde ancora: controlla con 7_stato_servizi.bat" }
exit 0
