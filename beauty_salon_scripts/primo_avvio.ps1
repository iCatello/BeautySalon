<#
 Primo avvio guidato: prepara le impostazioni, costruisce e avvia database + API + sito e controlla che funzionino.
 Si puo' rilanciare in qualsiasi momento: non sovrascrive nulla di gia' configurato.

 Esempio:  .\primo_avvio.ps1 -AdminEmail mia.email@gmail.com
#>
param(
    [string]$AdminEmail,
    [string]$GoogleClientId,
    [string]$GoogleClientSecret,
    [switch]$SkipBuild,
    [int]$WaitSeconds = 180
)

. "$PSScriptRoot\lib.ps1"
$root = Get-ProjectRoot
Set-Location $root

Write-Host "========================================================"
Write-Host "  BEAUTY SALON - Primo avvio guidato"
Write-Host "========================================================"

# ---------------------------------------------------------------- 1. Podman / Docker
Write-Step "[1/5] Controllo di Podman / Docker"
$compose = Get-ComposeCommand
if (-not $compose) {
    Stop-WithError "Nessun 'compose' trovato. Installa Podman Desktop (https://podman-desktop.io) oppure Docker Desktop e riapri il terminale."
}
Write-Ok "Trovato: $($compose.Exe) $($compose.Prefix -join ' ')"
if (-not (Test-EngineRunning $compose)) {
    if ($compose.Engine -eq 'podman') { Stop-WithError "Podman non risponde. Avvia la macchina virtuale con:  podman machine start   (oppure apri Podman Desktop)." }
    Stop-WithError "Docker non risponde. Avvia Docker Desktop e riprova."
}

# ---------------------------------------------------------------- 2. .env
Write-Step "[2/5] Segreti e impostazioni (file .env)"
$envFile = Join-Path $root ".env"
if (-not (Test-Path $envFile)) {
    if (-not $AdminEmail) { $AdminEmail = Read-Host "Email dell'account Google che sara' l'AMMINISTRATORE" }
    $AdminEmail = "$AdminEmail".Trim()
    & "$PSScriptRoot\init_env.ps1" -AdminEmail $AdminEmail -Quiet
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $envFile)) { Stop-WithError "Creazione di .env non riuscita." }
} else {
    Write-Ok ".env gia' presente"
    $current = Read-DotEnv $envFile
    if (-not $current['ADMIN_EMAIL']) {
        if (-not $AdminEmail) { $AdminEmail = Read-Host "ADMIN_EMAIL e' vuota. Email dell'account Google dell'amministratore" }
        Set-DotEnvValue $envFile 'ADMIN_EMAIL' $AdminEmail.Trim().ToLower()
        Write-Ok "ADMIN_EMAIL impostata"
    }
}
$dotenv = Read-DotEnv $envFile

# ---------------------------------------------------------------- 3. frontend-web/.env.local
Write-Step "[3/5] Impostazioni del sito (frontend-web\.env.local)"
$localFile = Join-Path $root "frontend-web\.env.local"
if (-not (Test-Path $localFile)) {
    Copy-Item (Join-Path $root "frontend-web\.env.local.example") $localFile
    Set-DotEnvValue $localFile 'AUTH_SECRET' (New-RandomSecret 44)
    Set-DotEnvValue $localFile 'BACKEND_JWT_SECRET' $dotenv['JWT_SECRET']
    Write-Ok "Creato .env.local con segreti casuali"

    if (-not $GoogleClientId) {
        Write-Host ""
        Write-Host "Per il login con Google servono le credenziali OAuth (Google Cloud Console > API e servizi > Credenziali):"
        Write-Host "  - Tipo: ID client OAuth, applicazione Web"
        Write-Host "  - URI di reindirizzamento autorizzato:  http://localhost:3000/api/auth/callback/google"
        Write-Host "Puoi premere Invio per saltare e inserirle dopo in frontend-web\.env.local."
        $GoogleClientId = Read-Host "ID client Google"
    }
    if ($GoogleClientId -and -not $GoogleClientSecret) { $GoogleClientSecret = Read-Secret "Segreto client Google (non viene mostrato)" }
    if ($GoogleClientId)     { Set-DotEnvValue $localFile 'AUTH_GOOGLE_ID' $GoogleClientId.Trim() }
    if ($GoogleClientSecret) { Set-DotEnvValue $localFile 'AUTH_GOOGLE_SECRET' $GoogleClientSecret.Trim() }
    # Lo stesso client "Web" serve all'app mobile per verificare i token Google
    if ($GoogleClientId -and -not $dotenv['GOOGLE_WEB_CLIENT_ID']) { Set-DotEnvValue $envFile 'GOOGLE_WEB_CLIENT_ID' $GoogleClientId.Trim() }
} else {
    Write-Ok ".env.local gia' presente"
}
$local = Read-DotEnv $localFile
foreach ($key in @('AUTH_SECRET', 'AUTH_GOOGLE_ID', 'AUTH_GOOGLE_SECRET')) {
    if (-not $local[$key]) { Write-Warn "$key e' vuota in frontend-web\.env.local: il login con Google non funzionera' finche' non la compili." }
}
if ($local['AUTH_SECRET'] -and $local['AUTH_SECRET'] -eq $dotenv['JWT_SECRET']) { Write-Warn "AUTH_SECRET e JWT_SECRET sono uguali: devono essere diversi." }

# ---------------------------------------------------------------- 4. Avvio
Write-Step "[4/5] Costruzione e avvio dei servizi (la prima volta richiede alcuni minuti)"
$upArgs = @('up', '-d')
if (-not $SkipBuild) { $upArgs += '--build' }
$code = Invoke-Compose $compose $upArgs
if ($code -ne 0) { Stop-WithError "Avvio non riuscito (codice $code). Per i dettagli: $($compose.Exe) $($compose.Prefix -join ' ') logs" }

# ---------------------------------------------------------------- 5. Verifica
Write-Step "[5/5] Attendo che i servizi rispondano"
$apiOk = Wait-Http "http://localhost:8085/api/health" $WaitSeconds
if ($apiOk) { Write-Ok "API pronta  (http://localhost:8085/api/health)" } else { Write-Warn "L'API non risponde dopo $WaitSeconds secondi." }
$webOk = Wait-Http "http://localhost:3000/login" $WaitSeconds
if ($webOk) { Write-Ok "Sito pronto (http://localhost:3000)" } else { Write-Warn "Il sito non risponde dopo $WaitSeconds secondi." }

if (-not ($apiOk -and $webOk)) {
    Write-Host ""
    Write-Host "Ultime righe del registro dell'API:" -ForegroundColor Yellow
    [void](Invoke-Compose $compose @('logs', '--tail', '40', 'backend'))
    Stop-WithError "Qualcosa non e' partito: controlla il registro qui sopra (errori comuni: password del database cambiata su un volume esistente, porta occupata)."
}

$adminShown = (Read-DotEnv $envFile)['ADMIN_EMAIL']
Write-Host ""
Write-Host "========================================================" -ForegroundColor Green
Write-Host "  TUTTO PRONTO" -ForegroundColor Green
Write-Host "========================================================" -ForegroundColor Green
Write-Host "  Sito:          http://localhost:3000"
Write-Host "  API / Swagger: http://localhost:8085/swagger   (solo in sviluppo)"
Write-Host ""
Write-Host "  1. Apri il sito e accedi con Google usando:  $adminShown"
Write-Host "     Quell'account ha il ruolo Admin: crea il primo salone e invita il suo responsabile."
Write-Host "     Oppure carica subito i dati di partenza (salone, 2 operatori, servizi):  beauty_salon_scripts\9_carica_dati_iniziali.bat"
Write-Host "  2. App mobile:  beauty_salon_scripts\6_avvia_app_mobile.bat"
Write-Host "  3. Stato:       beauty_salon_scripts\7_stato_servizi.bat"
Write-Host "  4. Fermare:     beauty_salon_scripts\8_ferma_servizi.bat"
exit 0
