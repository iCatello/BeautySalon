<#
 Copia di sicurezza del database (file .sql) nella cartella "backup" del progetto.
 Funziona con il container in esecuzione (beauty-salon-db). Tiene gli ultimi N backup e cancella i piu' vecchi.

 Esempio:  .\backup_database.ps1
           .\backup_database.ps1 -Cartella D:\Backup\salone -Mantieni 30
#>
param(
    [string]$Cartella,
    [string]$Container = "beauty-salon-db",
    [int]$Mantieni = 14,
    [string]$Prefisso = "salon_db"
)

. "$PSScriptRoot\lib.ps1"
$root = Get-ProjectRoot
if (-not $Cartella) { $Cartella = Join-Path $root "backup" }

$compose = Get-ComposeCommand
if (-not $compose) { Stop-WithError "Nessun 'compose' trovato (Podman o Docker)." }
$engine = $compose.Engine
if (-not (Test-EngineRunning $compose)) { Stop-WithError "$engine non risponde. Avvialo (Podman: 'podman machine start') e riprova." }

$running = @(& $engine ps --format "{{.Names}}")
if ($running -notcontains $Container) {
    Stop-WithError "Il container '$Container' non e' in esecuzione. Avvia i servizi con 1_start_podman_compose.bat e riprova."
}

if (-not (Test-Path $Cartella)) { New-Item -ItemType Directory -Path $Cartella | Out-Null }
$name = "{0}_{1}.sql" -f $Prefisso, (Get-Date -Format "yyyyMMdd_HHmmss")
$target = Join-Path $Cartella $name

Write-Info "Creo il backup del database..."
& $engine exec $Container pg_dump -U salon_user -d salon_db --no-owner --clean --if-exists -f "/tmp/$name"
if ($LASTEXITCODE -ne 0) { Stop-WithError "pg_dump non riuscito (codice $LASTEXITCODE)." }

& $engine cp "${Container}:/tmp/$name" $target
$copyCode = $LASTEXITCODE
& $engine exec $Container rm -f "/tmp/$name" | Out-Null
if ($copyCode -ne 0) { Stop-WithError "Copia del backup fuori dal container non riuscita (codice $copyCode)." }

# Controlli sul file ottenuto
if (-not (Test-Path $target) -or (Get-Item $target).Length -lt 200) { Stop-WithError "Il file di backup e' vuoto o mancante: $target" }
$head = (Get-Content -Path $target -TotalCount 15) -join "`n"
if ($head -notmatch 'PostgreSQL database dump') { Stop-WithError "Il file creato non sembra un backup valido: $target" }

$sizeKb = [Math]::Round((Get-Item $target).Length / 1KB, 1)
Write-Ok "Backup creato: $target ($sizeKb KB)"

# Conserva solo gli ultimi $Mantieni backup con questo prefisso
$old = @(Get-ChildItem -Path $Cartella -File | Where-Object { $_.Name -match ("^" + [regex]::Escape($Prefisso) + "_\d{8}_\d{6}\.sql$") } | Sort-Object Name -Descending | Select-Object -Skip $Mantieni)
foreach ($f in $old) { Remove-Item -Path $f.FullName -Force; Write-Info "Rimosso backup vecchio: $($f.Name)" }
Write-Info "Conservo gli ultimi $Mantieni backup. Copia la cartella '$Cartella' anche su un altro disco o nel cloud."
exit 0
