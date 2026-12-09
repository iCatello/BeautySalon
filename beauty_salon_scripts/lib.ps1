# Funzioni comuni agli script PowerShell. Si usano con:  . "$PSScriptRoot\lib.ps1"

function Write-Step([string]$Text) { Write-Host ""; Write-Host $Text -ForegroundColor Cyan }
function Write-Ok([string]$Text)   { Write-Host "[OK] $Text" -ForegroundColor Green }
function Write-Info([string]$Text) { Write-Host "[INFO] $Text" }
function Write-Warn([string]$Text) { Write-Host "[ATTENZIONE] $Text" -ForegroundColor Yellow }
function Stop-WithError([string]$Text) { Write-Host "[ERRORE] $Text" -ForegroundColor Red; exit 1 }

# Cartella principale del progetto (la cartella sopra beauty_salon_scripts)
function Get-ProjectRoot { return (Split-Path -Parent $PSScriptRoot) }

# Trova podman o docker con il relativo "compose". Restituisce un oggetto con Engine, Exe, Prefix; $null se manca tutto.
function Get-ComposeCommand {
    if (Get-Command podman -ErrorAction SilentlyContinue) {
        try { & podman compose version *> $null } catch { $global:LASTEXITCODE = 1 }
        if ($LASTEXITCODE -eq 0) { return [pscustomobject]@{ Engine = 'podman'; Exe = 'podman'; Prefix = @('compose') } }
        if (Get-Command podman-compose -ErrorAction SilentlyContinue) { return [pscustomobject]@{ Engine = 'podman'; Exe = 'podman-compose'; Prefix = @() } }
    }
    if (Get-Command docker -ErrorAction SilentlyContinue) {
        try { & docker compose version *> $null } catch { $global:LASTEXITCODE = 1 }
        if ($LASTEXITCODE -eq 0) { return [pscustomobject]@{ Engine = 'docker'; Exe = 'docker'; Prefix = @('compose') } }
    }
    return $null
}

# True se il motore dei container risponde (con Podman su Windows serve "podman machine start")
function Test-EngineRunning($Compose) {
    try { & $Compose.Engine info *> $null } catch { return $false }
    return ($LASTEXITCODE -eq 0)
}

# Esegue "<compose> -f docker-compose.yml <argomenti>" e restituisce SOLO il codice di uscita.
# L'output del programma va a video (Out-Host): se finisse nel valore restituito, il codice diventerebbe una lista di righe.
function Invoke-Compose($Compose, [string[]]$ComposeArgs) {
    & $Compose.Exe @($Compose.Prefix) -f docker-compose.yml @ComposeArgs | Out-Host
    return $LASTEXITCODE
}

function Read-DotEnv([string]$Path) {
    $values = @{}
    if (-not (Test-Path $Path)) { return $values }
    foreach ($line in Get-Content -Path $Path) {
        if ($line -match '^\s*#' -or $line -notmatch '=') { continue }
        $idx = $line.IndexOf('=')
        $values[$line.Substring(0, $idx).Trim()] = $line.Substring($idx + 1).Trim()
    }
    return $values
}

# Imposta CHIAVE=valore in un file .env (sostituisce la riga se esiste, altrimenti la aggiunge)
function Set-DotEnvValue([string]$Path, [string]$Key, [string]$Value) {
    $lines = @()
    if (Test-Path $Path) { $lines = @(Get-Content -Path $Path) }
    $found = $false
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match ("^\s*" + [regex]::Escape($Key) + "=")) { $lines[$i] = "$Key=$Value"; $found = $true; break }
    }
    if (-not $found) { $lines += "$Key=$Value" }
    Set-Content -Path $Path -Value $lines -Encoding ascii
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

# Legge un valore riservato senza mostrarlo a schermo
function Read-Secret([string]$Prompt) {
    $secure = Read-Host -Prompt $Prompt -AsSecureString
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringAuto($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}

# Attende che un indirizzo risponda 200. Restituisce $true/$false.
function Wait-Http([string]$Url, [int]$TimeoutSeconds = 180) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $r = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5
            if ($r.StatusCode -eq 200) { return $true }
        } catch { }
        Start-Sleep -Seconds 3
    }
    return $false
}

function Get-LanIPv4 {
    try {
        $ips = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
            Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.InterfaceAlias -notmatch 'vEthernet|WSL|Loopback|VirtualBox|VMware|Docker' } |
            Sort-Object -Property InterfaceMetric
        if ($ips) { return @($ips)[0].IPAddress }
    } catch { }
    return $null
}
