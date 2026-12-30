<#
 Raccoglie le informazioni utili a capire perche' qualcosa non parte e le salva in diagnostica.txt
 (i segreti NON vengono scritti: si indica solo se sono impostati e quanto sono lunghi).
 Con -ProvaBuild prova anche a costruire le immagini (richiede qualche minuto) e salva le ultime righe degli errori.

 Esempio:  .\diagnostica.ps1
           .\diagnostica.ps1 -ProvaBuild
#>
param([switch]$ProvaBuild)

. "$PSScriptRoot\lib.ps1"
$root = Get-ProjectRoot
Set-Location $root
$report = New-Object System.Collections.ArrayList
function Add-Line([string]$Text = "") { [void]$report.Add($Text); Write-Host $Text }
function Add-Section([string]$Title) { Add-Line ""; Add-Line ("=== " + $Title) }
function Get-Output([scriptblock]$Block, [int]$Last = 40) {
    try { $out = & $Block 2>&1 | ForEach-Object { "$_" } } catch { $out = @("(errore: $($_.Exception.Message))") }
    return @($out | Select-Object -Last $Last)
}

Add-Line "BEAUTY SALON - diagnostica $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Add-Line "Cartella progetto: $root"

Add-Section "Sistema"
Add-Line "PowerShell: $($PSVersionTable.PSVersion)"
try { Add-Line "Sistema operativo: $([System.Runtime.InteropServices.RuntimeInformation]::OSDescription)" } catch { }

Add-Section "Strumenti installati"
foreach ($tool in @('podman', 'docker', 'podman-compose', 'docker-compose', 'node', 'npm', 'dotnet', 'git')) {
    $cmd = Get-Command $tool -ErrorAction SilentlyContinue
    if (-not $cmd) { Add-Line ("  {0,-15} NON TROVATO" -f $tool); continue }
    $v = Get-Output { & $tool --version } 1
    Add-Line ("  {0,-15} {1}" -f $tool, ($v -join ' '))
}

$compose = Get-ComposeCommand
Add-Section "Motore dei container"
if (-not $compose) { Add-Line "  Nessun 'compose' utilizzabile (serve Podman con compose, oppure Docker Desktop)." }
else {
    Add-Line "  Comando compose: $($compose.Exe) $($compose.Prefix -join ' ')"
    Add-Line "  Il motore risponde: $(Test-EngineRunning $compose)"
    if ($compose.Engine -eq 'podman') { Get-Output { & podman machine list } 6 | ForEach-Object { Add-Line "  $_" } }
}

Add-Section "Impostazioni (.env, i segreti non vengono mostrati)"
function Show-Env([string]$Path, [string[]]$Keys) {
    if (-not (Test-Path $Path)) { Add-Line "  FILE MANCANTE: $Path"; return $null }
    $values = Read-DotEnv $Path
    foreach ($k in $Keys) {
        $v = $values[$k]
        if (-not $v) { Add-Line ("  {0,-26} VUOTA" -f $k) }
        elseif ($k -match 'SECRET|PASSWORD|KEY|TOKEN') { Add-Line ("  {0,-26} impostata ({1} caratteri)" -f $k, $v.Length) }
        else { Add-Line ("  {0,-26} {1}" -f $k, $v) }
    }
    return $values
}
$rootEnv = Show-Env (Join-Path $root ".env") @('POSTGRES_PASSWORD', 'JWT_SECRET', 'ADMIN_EMAIL', 'FRONTEND_URL', 'ASPNETCORE_ENVIRONMENT', 'API_BIND', 'GOOGLE_WEB_CLIENT_ID', 'GOOGLE_IOS_CLIENT_ID', 'GOOGLE_ANDROID_CLIENT_ID', 'APPLE_BUNDLE_ID')
Add-Line "  frontend-web\.env.local:"
$webEnv = Show-Env (Join-Path $root "frontend-web\.env.local") @('AUTH_SECRET', 'AUTH_GOOGLE_ID', 'AUTH_GOOGLE_SECRET', 'BACKEND_JWT_SECRET')
if ($rootEnv -and $webEnv) {
    if ($webEnv['AUTH_SECRET'] -and $webEnv['AUTH_SECRET'] -eq $rootEnv['JWT_SECRET']) { Add-Line "  ! AUTH_SECRET e JWT_SECRET sono UGUALI (devono essere diversi)" }
    if ($webEnv['BACKEND_JWT_SECRET'] -and $rootEnv['JWT_SECRET'] -and $webEnv['BACKEND_JWT_SECRET'] -ne $rootEnv['JWT_SECRET']) { Add-Line "  ! BACKEND_JWT_SECRET del sito e JWT_SECRET del file .env sono DIVERSI (con Docker viene passato in automatico, ma in sviluppo locale devono coincidere)" }
    if ($rootEnv['POSTGRES_PASSWORD'] -and $rootEnv['POSTGRES_PASSWORD'] -match '[;=''" ]') { Add-Line "  ! POSTGRES_PASSWORD contiene caratteri che rompono la stringa di connessione (; = apici spazi)" }
    if ($rootEnv['JWT_SECRET'] -and $rootEnv['JWT_SECRET'].Length -lt 32) { Add-Line "  ! JWT_SECRET e' piu' corto di 32 caratteri: l'API non parte" }
}

Add-Section "Porte (3000 sito, 8085 API, 5432 database)"
foreach ($port in 3000, 8085, 5432) {
    $state = "libera"
    try {
        $c = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction Stop | Select-Object -First 1
        if ($c) { $state = "IN USO (processo $($c.OwningProcess))" }
    } catch {
        $tcp = New-Object System.Net.Sockets.TcpClient
        try { $tcp.Connect('127.0.0.1', $port); $state = "in ascolto" } catch { } finally { $tcp.Close() }
    }
    Add-Line ("  {0,-5} {1}" -f $port, $state)
}

if ($compose) {
    Add-Section "Container"
    Get-Output { Invoke-Compose $compose @('ps', '-a') | Out-Null } 1 | Out-Null
    foreach ($line in (Get-Output { & $compose.Exe @($compose.Prefix) -f docker-compose.yml ps -a } 12)) { Add-Line "  $line" }

    foreach ($svc in 'postgres', 'backend', 'frontend') {
        Add-Section "Ultime righe del registro: $svc"
        foreach ($line in (Get-Output { & $compose.Exe @($compose.Prefix) -f docker-compose.yml logs --tail 40 $svc } 40)) { Add-Line "  $line" }
    }
}

Add-Section "Risposta dei servizi"
foreach ($t in @(@('API', 'http://localhost:8085/api/health'), @('Sito', 'http://localhost:3000/login'))) {
    $state = "NON risponde"
    try { $r = Invoke-WebRequest -Uri $t[1] -UseBasicParsing -TimeoutSec 5; $state = "risponde ($($r.StatusCode))" } catch { }
    Add-Line ("  {0,-5} {1}  {2}" -f $t[0], $state, $t[1])
}

if ($ProvaBuild) {
    if (-not $compose) { Add-Line "(build saltata: nessun motore)" }
    else {
        foreach ($b in @(@('frontend', 'frontend-web'), @('backend', 'backend'))) {
            Add-Section "Prova di costruzione: $($b[0])"
            Write-Host "  (puo' richiedere alcuni minuti...)"
            $out = Get-Output { & $compose.Engine build -t "bs-diag-$($b[0])" (Join-Path $root $b[1]) } 40
            $code = $LASTEXITCODE
            Add-Line "  Codice di uscita: $code"
            foreach ($line in $out) { Add-Line "  $line" }
        }
    }
} else {
    Add-Line ""
    Add-Line "Per provare anche la costruzione delle immagini (utile se l'avvio fallisce):  12_diagnostica.bat -ProvaBuild"
}

$outFile = Join-Path $root "diagnostica.txt"
Set-Content -Path $outFile -Value $report -Encoding UTF8
Write-Host ""
Write-Ok "Report salvato in $outFile (non contiene segreti: puoi allegarlo a una richiesta di aiuto)."
exit 0
