<#
 Prepara e avvia l'app mobile (Expo). Crea mobile\.env se manca, installa le dipendenze e avvia il server di sviluppo.

 Esempi:  .\avvia_app_mobile.ps1
          .\avvia_app_mobile.ps1 -Target telefono
 Target:  emulatore (Android Studio) | simulatore (iOS/web, stesso computer) | telefono (dispositivo fisico sulla stessa rete)
#>
param(
    [ValidateSet('', 'emulatore', 'simulatore', 'telefono')][string]$Target = '',
    [ValidateSet('start', 'android', 'ios')][string]$Mode = 'start'
)

. "$PSScriptRoot\lib.ps1"
$root = Get-ProjectRoot
$mobile = Join-Path $root "mobile"

Write-Host "========================================================"
Write-Host "  BEAUTY SALON - App mobile (Expo)"
Write-Host "========================================================"

Write-Step "[1/4] Controllo di Node.js"
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { Stop-WithError "Node.js non trovato. Installa la versione LTS da https://nodejs.org e riapri il terminale." }
$nodeMajor = [int](((& node -v) -replace '^v', '').Split('.')[0])
if ($nodeMajor -lt 20) { Stop-WithError "Serve Node.js 20 o successivo (trovato $nodeMajor)." }
Write-Ok "Node.js $(& node -v)"

Write-Step "[2/4] Impostazioni (mobile\.env)"
$mobileEnv = Join-Path $mobile ".env"
$rootEnv = Join-Path $root ".env"
if (-not (Test-Path $mobileEnv)) {
    if (-not $Target) {
        Write-Host "Dove proverai l'app?"
        Write-Host "  1) Emulatore Android (Android Studio)"
        Write-Host "  2) Simulatore iOS o browser (stesso computer)"
        Write-Host "  3) Telefono fisico (collegato alla stessa rete Wi-Fi del computer)"
        $choice = Read-Host "Scelta [1-3]"
        $Target = @{ '1' = 'emulatore'; '2' = 'simulatore'; '3' = 'telefono' }[$choice]
        if (-not $Target) { $Target = 'simulatore' }
    }
    switch ($Target) {
        'emulatore'  { $apiUrl = 'http://10.0.2.2:8085/api' }
        'simulatore' { $apiUrl = 'http://localhost:8085/api' }
        'telefono' {
            $ip = Get-LanIPv4
            if (-not $ip) { $ip = Read-Host "Non riesco a trovare l'IP del computer. Scrivilo (es. 192.168.1.20)" }
            $apiUrl = "http://${ip}:8085/api"
            if ((Test-Path $rootEnv) -and ((Read-DotEnv $rootEnv)['API_BIND'] -ne '0.0.0.0')) {
                Write-Warn "Per raggiungere l'API dal telefono la porta 8085 deve essere aperta alla rete locale (API_BIND=0.0.0.0)."
                Write-Warn "Fallo solo su una rete di cui ti fidi (casa/ufficio), mai su Wi-Fi pubblici. Il database resta raggiungibile solo dal computer."
                $ans = Read-Host "Apro la porta e riavvio l'API? [s/N]"
                if ($ans -match '^[sSyY]') {
                    Set-DotEnvValue $rootEnv 'API_BIND' '0.0.0.0'
                    $compose = Get-ComposeCommand
                    if ($compose) { Push-Location $root; [void](Invoke-Compose $compose @('up', '-d', 'backend')); Pop-Location }
                    Write-Info "Se Windows chiede il permesso del firewall per la porta 8085, consentilo per la rete privata."
                }
            }
        }
    }
    Copy-Item (Join-Path $mobile ".env.example") $mobileEnv
    Set-DotEnvValue $mobileEnv 'EXPO_PUBLIC_API_URL' $apiUrl
    if (Test-Path $rootEnv) {
        $r = Read-DotEnv $rootEnv
        if ($r['GOOGLE_WEB_CLIENT_ID'])     { Set-DotEnvValue $mobileEnv 'EXPO_PUBLIC_GOOGLE_WEB_CLIENT_ID' $r['GOOGLE_WEB_CLIENT_ID'] }
        if ($r['GOOGLE_IOS_CLIENT_ID'])     { Set-DotEnvValue $mobileEnv 'EXPO_PUBLIC_GOOGLE_IOS_CLIENT_ID' $r['GOOGLE_IOS_CLIENT_ID'] }
        if ($r['GOOGLE_ANDROID_CLIENT_ID']) { Set-DotEnvValue $mobileEnv 'EXPO_PUBLIC_GOOGLE_ANDROID_CLIENT_ID' $r['GOOGLE_ANDROID_CLIENT_ID'] }
    }
    Write-Ok "Creato mobile\.env  (API: $apiUrl)"
} else {
    Write-Ok "mobile\.env gia' presente  (API: $((Read-DotEnv $mobileEnv)['EXPO_PUBLIC_API_URL']))"
}
$m = Read-DotEnv $mobileEnv
if (-not ($m['EXPO_PUBLIC_GOOGLE_WEB_CLIENT_ID'] -or $m['EXPO_PUBLIC_GOOGLE_IOS_CLIENT_ID'] -or $m['EXPO_PUBLIC_GOOGLE_ANDROID_CLIENT_ID'])) {
    Write-Warn "Nessun client ID Google in mobile\.env: l'accesso con Google nell'app non sara' disponibile (vedi documentazione\APP_MOBILE_CLIENTI.md)."
}

Write-Step "[3/4] Dipendenze"
Push-Location $mobile
try {
    if (-not (Test-Path (Join-Path $mobile "node_modules"))) {
        Write-Info "Installazione delle dipendenze (prima volta: qualche minuto)..."
        & npm install --no-audit --no-fund
        if ($LASTEXITCODE -ne 0) { Stop-WithError "npm install non riuscito." }
    } else {
        Write-Ok "Dipendenze gia' installate"
    }

    Write-Step "[4/4] Avvio"
    Write-Host "L'accesso con Google e Apple NON funziona in Expo Go: serve una 'development build'."
    Write-Host "  Android:  .\avvia_app_mobile.ps1 -Mode android   (richiede Android Studio / SDK)"
    Write-Host "  iOS:      solo su Mac con Xcode (-Mode ios)"
    Write-Host ""
    switch ($Mode) {
        'android' { & npx expo run:android }
        'ios'     { & npx expo run:ios }
        default   { & npx expo start }
    }
} finally {
    Pop-Location
}
