<#
 Primo caricamento dei dati: salone, orari di apertura, chiusure, operatori con i loro turni e listino servizi.
 Legge tutto da dati_iniziali.json (modificalo prima di lanciare lo script) e usa l'API come amministratore,
 quindi valgono le stesse regole e gli stessi controlli dell'applicazione.

 Si puo' rilanciare: il salone e' riconosciuto dal nome, gli operatori dall'email, i servizi dal nome.
 Se il salone esiste gia', orari e impostazioni non vengono toccati: si aggiunge solo cio' che manca.

 Prerequisiti: servizi avviati (5_primo_avvio.bat) e utente amministratore creato (ADMIN_EMAIL nel file .env).

 Esempio:  .\carica_dati_iniziali.ps1
           .\carica_dati_iniziali.ps1 -File "C:\miei_dati\salone.json" -Yes
#>
param(
    [string]$File = (Join-Path $PSScriptRoot "dati_iniziali.json"),
    [string]$ApiUrl = "http://localhost:8085/api",
    [string]$AdminEmail,
    [switch]$Yes
)

. "$PSScriptRoot\lib.ps1"
$ErrorActionPreference = "Stop"
$root = Get-ProjectRoot
$ApiUrl = $ApiUrl.TrimEnd('/')

# ------------------------------------------------------------------ utilita'
function ConvertTo-Base64Url([byte[]]$Bytes) {
    return [Convert]::ToBase64String($Bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

# Token di breve durata (10 minuti) firmato con il segreto del file .env: identifica l'amministratore presso l'API
function New-AdminToken([string]$Email, [string]$Secret) {
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $header = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $claims = @{ sub = $Email; email = $Email; iss = 'beauty-salon-frontend'; aud = 'beauty-salon-api'; iat = $now; exp = $now + 600 }
    $payload = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($claims | ConvertTo-Json -Compress)))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256
    $hmac.Key = [Text.Encoding]::UTF8.GetBytes($Secret)
    $signature = ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes("$header.$payload")))
    return "$header.$payload.$signature"
}

function Get-ErrorText($ErrorRecord) {
    $text = $null
    if ($ErrorRecord.ErrorDetails -and $ErrorRecord.ErrorDetails.Message) { $text = $ErrorRecord.ErrorDetails.Message }
    elseif ($ErrorRecord.Exception -and $ErrorRecord.Exception.Response) {
        try {
            $reader = New-Object System.IO.StreamReader($ErrorRecord.Exception.Response.GetResponseStream())
            $text = $reader.ReadToEnd()
        } catch { }
    }
    if (-not $text) { $text = $ErrorRecord.Exception.Message }
    $code = ''
    try { $code = "HTTP " + [int]$ErrorRecord.Exception.Response.StatusCode + ": " } catch { }
    return ($code + ($text -replace '^"|"$', '')).Trim()
}

# Chiamata all'API. Il corpo e' inviato in UTF-8 (altrimenti le lettere accentate si rovinano).
function Invoke-Api([string]$Method, [string]$Path, $Body = $null) {
    $request = @{
        Method  = $Method
        Uri     = "$ApiUrl$Path"
        Headers = @{ Authorization = "Bearer $script:Token" }
    }
    if ($null -ne $Body) {
        $request.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 10 -Compress))
        $request.ContentType = 'application/json; charset=utf-8'
    }
    try {
        return Invoke-RestMethod @request
    } catch {
        throw "$Method $Path -> $(Get-ErrorText $_)"
    }
}

# Elenco dall'API come vera lista di elementi. Invoke-RestMethod puo' restituire l'intero array come UN solo oggetto
# (e allora un confronto per elemento vedrebbe una riga sola): si appiattisce sempre.
function Get-ApiList([string]$Path) {
    $items = New-Object System.Collections.ArrayList
    foreach ($x in @(Invoke-Api 'GET' $Path)) {
        if ($null -eq $x) { continue }
        # Qualsiasi raccolta (array o lista) viene aperta; un singolo oggetto o un testo resta com'e'
        if ($x -is [System.Collections.IEnumerable] -and $x -isnot [string]) { foreach ($y in $x) { if ($null -ne $y) { [void]$items.Add($y) } } } else { [void]$items.Add($x) }
    }
    # Niente virgola davanti: ogni elemento esce da solo e chi chiama lo raccoglie con @(...)
    return $items.ToArray()
}

$script:Days = @{ lunedi = 1; martedi = 2; mercoledi = 3; giovedi = 4; venerdi = 5; sabato = 6; domenica = 0 }
function Get-DayNumber([string]$Name) {
    $n = "$Name".Trim().ToLowerInvariant().Normalize([Text.NormalizationForm]::FormD)
    $n = -join ($n.ToCharArray() | Where-Object { [Globalization.CharUnicodeInfo]::GetUnicodeCategory($_) -ne 'NonSpacingMark' })
    if ($script:Days.ContainsKey($n)) { return [int]$script:Days[$n] }
    return $null
}

function Test-TimeText([string]$Text) { return ($Text -match '^([01]?\d|2[0-3]):[0-5]\d$') }
function Format-Time([string]$Text) { $p = $Text.Split(':'); return ('{0:00}:{1:00}:00' -f [int]$p[0], [int]$p[1]) }
function ConvertTo-Minutes([string]$Text) { $p = $Text.Split(':'); return ([int]$p[0] * 60 + [int]$p[1]) }
function Get-OrDefault($Value, [int]$Default) { if ($null -ne $Value -and "$Value" -ne '') { return [int]$Value } else { return $Default } }
function Get-OrNull($Value) { if ($null -ne $Value -and "$Value" -ne '') { return "$Value" } else { return $null } }

function Test-WindowTimes([string]$Where, $From, $To, $BreakFrom, $BreakTo, $Errors) {
    if (-not (Test-TimeText "$From") -or -not (Test-TimeText "$To")) { [void]$Errors.Add("${Where}: orari non validi (usa HH:mm)."); return }
    if ((ConvertTo-Minutes $To) -le (ConvertTo-Minutes $From)) { [void]$Errors.Add("${Where}: la fine deve essere dopo l'inizio."); return }
    if ($BreakFrom -or $BreakTo) {
        if (-not (Test-TimeText "$BreakFrom") -or -not (Test-TimeText "$BreakTo")) { [void]$Errors.Add("${Where}: pausa non valida (servono entrambi pausaDa e pausaA, formato HH:mm)."); return }
        $bf = ConvertTo-Minutes $BreakFrom; $bt = ConvertTo-Minutes $BreakTo
        if ($bt -le $bf -or $bf -le (ConvertTo-Minutes $From) -or $bt -ge (ConvertTo-Minutes $To)) { [void]$Errors.Add("${Where}: la pausa deve stare dentro l'orario.") }
    }
}

# ------------------------------------------------------------------ 1. impostazioni e file
Write-Host "========================================================"
Write-Host "  BEAUTY SALON - Primo caricamento dei dati"
Write-Host "========================================================"

Write-Step "[1/7] Lettura del file e controlli"
$envFile = Join-Path $root ".env"
if (-not (Test-Path $envFile)) { Stop-WithError "File .env non trovato: esegui prima 5_primo_avvio.bat." }
$dotenv = Read-DotEnv $envFile
if (-not $dotenv['JWT_SECRET']) { Stop-WithError "JWT_SECRET manca nel file .env." }
if (-not $AdminEmail) { $AdminEmail = $dotenv['ADMIN_EMAIL'] }
if (-not $AdminEmail) { Stop-WithError "Email dell'amministratore non trovata: imposta ADMIN_EMAIL nel file .env oppure usa -AdminEmail." }
$AdminEmail = $AdminEmail.Trim().ToLowerInvariant()

if (-not (Test-Path $File)) { Stop-WithError "File dati non trovato: $File" }
try { $data = Get-Content -Raw -Encoding UTF8 -Path $File | ConvertFrom-Json }
catch { Stop-WithError "Il file $File non e' un JSON valido: $($_.Exception.Message)" }

$errors = New-Object System.Collections.ArrayList
$s = $data.salone
if (-not $s -or -not $s.nome -or -not $s.indirizzo -or -not $s.citta) { [void]$errors.Add("salone: servono almeno nome, indirizzo e citta'.") }

foreach ($o in @($data.orariApertura)) {
    $d = Get-DayNumber $o.giorno
    if ($null -eq $d) { [void]$errors.Add("orariApertura: giorno non valido '$($o.giorno)'."); continue }
    Test-WindowTimes "orariApertura/$($o.giorno)" $o.apertura $o.chiusura $o.pausaDa $o.pausaA $errors
}
foreach ($c in @($data.chiusure)) {
    $a = [datetime]::MinValue; $b = [datetime]::MinValue
    if (-not [datetime]::TryParseExact("$($c.dal)", 'yyyy-MM-dd', $null, 'None', [ref]$a) -or -not [datetime]::TryParseExact("$($c.al)", 'yyyy-MM-dd', $null, 'None', [ref]$b)) { [void]$errors.Add("chiusure: date non valide (usa AAAA-MM-GG): '$($c.dal)' - '$($c.al)'."); continue }
    if ($b -lt $a) { [void]$errors.Add("chiusure: '$($c.motivo)' finisce prima di iniziare.") }
}

$emails = @{}
$roleNames = @('Staff', 'Senior', 'Receptionist', 'Manager')
foreach ($op in @($data.operatori)) {
    $label = "operatore $($op.nome) $($op.cognome)"
    if (-not $op.nome -or -not $op.cognome) { [void]$errors.Add("operatori: nome e cognome obbligatori."); continue }
    if ("$($op.email)" -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') { [void]$errors.Add("${label}: email non valida '$($op.email)'."); continue }
    $mail = "$($op.email)".Trim().ToLowerInvariant()
    if ($emails.ContainsKey($mail)) { [void]$errors.Add("${label}: email duplicata '$mail'."); continue }
    $emails[$mail] = $true
    if ($op.ruolo -and ($roleNames -notcontains $op.ruolo)) { [void]$errors.Add("${label}: ruolo '$($op.ruolo)' non valido (usa: $($roleNames -join ', '))") }
    foreach ($t in @($op.turni)) {
        if ($null -eq (Get-DayNumber $t.giorno)) { [void]$errors.Add("${label}: giorno non valido '$($t.giorno)'."); continue }
        Test-WindowTimes "$label/$($t.giorno)" $t.da $t.a $t.pausaDa $t.pausaA $errors
    }
}
$serviceNames = @{}
foreach ($sv in @($data.servizi)) {
    if (-not $sv.nome) { [void]$errors.Add("servizi: nome obbligatorio."); continue }
    $label = "servizio '$($sv.nome)'"
    if ($serviceNames.ContainsKey("$($sv.nome)".ToLowerInvariant())) { [void]$errors.Add("${label}: nome duplicato."); continue }
    $serviceNames["$($sv.nome)".ToLowerInvariant()] = $true
    if ($null -eq $sv.prezzo -or [double]$sv.prezzo -lt 0) { [void]$errors.Add("${label}: prezzo non valido.") }
    if ($null -eq $sv.durataMinuti -or [int]$sv.durataMinuti -le 0) { [void]$errors.Add("${label}: durataMinuti deve essere maggiore di 0.") }
    elseif ($sv.posaMinuti -and [int]$sv.posaMinuti -ge [int]$sv.durataMinuti) { [void]$errors.Add("${label}: posaMinuti deve essere minore di durataMinuti.") }
    if ($sv.operatori -is [string]) {
        if ($sv.operatori -ne 'tutti') { [void]$errors.Add("${label}: 'operatori' deve essere ""tutti"" oppure un elenco di email.") }
    } else {
        foreach ($m in @($sv.operatori)) { if (-not $emails.ContainsKey("$m".Trim().ToLowerInvariant())) { [void]$errors.Add("${label}: l'operatore '$m' non e' nell'elenco 'operatori'.") } }
    }
}

if ($errors.Count -gt 0) {
    Write-Host ""
    foreach ($e in $errors) { Write-Host "  - $e" -ForegroundColor Red }
    Stop-WithError "Il file $File contiene $($errors.Count) problema/i: correggili e rilancia (non e' stato creato nulla)."
}
Write-Ok ("File valido: {0} orari, {1} chiusure, {2} operatori, {3} servizi" -f @($data.orariApertura).Count, @($data.chiusure).Count, @($data.operatori).Count, @($data.servizi).Count)

$sample = @($data.operatori | Where-Object { "$($_.email)" -match '@example\.(com|org|net)$' })
if ($sample.Count -gt 0 -and -not $Yes) {
    Write-Warn "Gli operatori hanno email di ESEMPIO ($(($sample | ForEach-Object { $_.email }) -join ', '))."
    Write-Host "  Con queste email gli operatori non potranno accedere all'app. Meglio sostituirle in $File con quelle reali (account Google)."
    $answer = Read-Host "Continuare comunque? [s/N]"
    if ($answer -notmatch '^[sSyY]') { Write-Host "Interrotto: modifica il file e rilancia."; exit 0 }
}

# ------------------------------------------------------------------ 2. API e amministratore
Write-Step "[2/7] Collegamento all'API ($ApiUrl)"
if (-not (Wait-Http "$ApiUrl/health" 15)) { Stop-WithError "L'API non risponde su $ApiUrl. Avvia i servizi con 5_primo_avvio.bat (o controlla con 7_stato_servizi.bat)." }
Write-Ok "API raggiungibile"

$script:Token = New-AdminToken $AdminEmail $dotenv['JWT_SECRET']
try { $me = Invoke-Api 'GET' '/users/me' }
catch { Stop-WithError "L'utente '$AdminEmail' non risulta nel sistema. Riavvia l'API con ADMIN_EMAIL impostata (e quell'email) oppure esegui 4_grant_admin.bat $AdminEmail." }
if (-not (@($me.roles) | Where-Object { $_.roleName -eq 'Admin' })) {
    Stop-WithError "L'utente '$AdminEmail' esiste ma NON e' amministratore. Esegui 4_grant_admin.bat $AdminEmail e rilancia."
}
Write-Ok "Amministratore verificato: $AdminEmail"

$created = [ordered]@{ salone = 0; chiusure = 0; operatori = 0; servizi = 0; abilitazioni = 0 }
$skipped = [ordered]@{ salone = 0; chiusure = 0; operatori = 0; servizi = 0 }

# ------------------------------------------------------------------ 3. salone
Write-Step "[3/7] Salone"
$existing = @(Get-ApiList '/salons') | Where-Object { $_.name -ieq "$($s.nome)".Trim() } | Select-Object -First 1
$newSalon = $false
if ($existing) {
    $salonId = $existing.id
    $skipped.salone++
    Write-Info "Il salone '$($s.nome)' esiste gia': non modifico orari e impostazioni, aggiungo solo cio' che manca."
} else {
    $salonBody = @{
        name = "$($s.nome)".Trim(); address = "$($s.indirizzo)".Trim(); city = "$($s.citta)".Trim()
        phoneNumber = (Get-OrNull $s.telefono); email = (Get-OrNull $s.email); description = (Get-OrNull $s.descrizione)
    }
    $res = Invoke-Api 'POST' '/salons' $salonBody
    $salonId = $res.id
    $newSalon = $true
    $created.salone++
    Write-Ok "Salone creato: $($s.nome)"

    $salonBody.isActive = $true
    $salonBody.minAdvanceMinutes = Get-OrDefault $s.preavvisoMinimoMinuti 60
    $salonBody.maxAdvanceDays = Get-OrDefault $s.prenotabileFinoAGiorni 60
    $salonBody.freeCancellationHours = Get-OrDefault $s.annullamentoGratuitoOre 24
    $salonBody.slotIntervalMinutes = Get-OrDefault $s.intervalloOrariMinuti 15
    Invoke-Api 'PUT' "/salons/$salonId" $salonBody | Out-Null
    Write-Ok "Regole di prenotazione impostate"
}

# ------------------------------------------------------------------ 4. orari e chiusure
Write-Step "[4/7] Orari di apertura e chiusure"
if ($newSalon) {
    $hours = @(foreach ($o in @($data.orariApertura)) {
        @{
            dayOfWeek = (Get-DayNumber $o.giorno)
            openTime = (Format-Time $o.apertura); closeTime = (Format-Time $o.chiusura)
            breakStartTime = $(if ($o.pausaDa) { Format-Time $o.pausaDa } else { $null })
            breakEndTime = $(if ($o.pausaA) { Format-Time $o.pausaA } else { $null })
        }
    })
    if ($hours.Count -gt 0) {
        Invoke-Api 'PUT' "/salons/$salonId/opening-hours" $hours | Out-Null
        Write-Ok "$($hours.Count) giorni di apertura impostati"
    } else { Write-Warn "Nessun orario di apertura nel file: il salone sara' prenotabile in base ai soli turni degli operatori." }
}

$knownClosures = @{}
if (-not $newSalon) {
    foreach ($c in @(Get-ApiList "/salons/$salonId/closures")) { $knownClosures["$($c.startDate)|$($c.endDate)|$($c.isRecurringYearly)".ToLowerInvariant()] = $true }
}
foreach ($c in @($data.chiusure)) {
    $recurring = [bool]$c.ognAnno
    $key = "$($c.dal)|$($c.al)|$recurring".ToLowerInvariant()
    if ($knownClosures.ContainsKey($key)) { $skipped.chiusure++; continue }
    Invoke-Api 'POST' "/salons/$salonId/closures" @{ startDate = "$($c.dal)"; endDate = "$($c.al)"; reason = (Get-OrNull $c.motivo); isRecurringYearly = $recurring } | Out-Null
    $created.chiusure++
}
Write-Ok "Chiusure: $($created.chiusure) aggiunte, $($skipped.chiusure) gia' presenti"

# ------------------------------------------------------------------ 5. operatori
Write-Step "[5/7] Operatori e turni"
$operatorIds = @{}
$known = @{}
foreach ($o in @(Get-ApiList "/operators?salonId=$salonId")) { $known["$($o.email)".ToLowerInvariant()] = $o.id }
foreach ($op in @($data.operatori)) {
    $mail = "$($op.email)".Trim().ToLowerInvariant()
    $fullName = "$($op.nome) $($op.cognome)"
    if ($known.ContainsKey($mail)) {
        $operatorIds[$mail] = $known[$mail]
        $skipped.operatori++
        Write-Info "Operatore gia' presente: $fullName"
        continue
    }
    $roleIndex = [Math]::Max(0, [Array]::IndexOf($roleNames, $(if ($op.ruolo) { $op.ruolo } else { 'Staff' })))
    $res = Invoke-Api 'POST' '/operators' @{
        salonId = $salonId; firstName = "$($op.nome)".Trim(); lastName = "$($op.cognome)".Trim()
        email = $mail; phoneNumber = (Get-OrNull $op.telefono); role = $roleIndex
    }
    $operatorIds[$mail] = $res.id
    $created.operatori++

    $schedules = @(foreach ($t in @($op.turni)) {
        @{
            dayOfWeek = (Get-DayNumber $t.giorno); startTime = (Format-Time $t.da); endTime = (Format-Time $t.a)
            breakStartTime = $(if ($t.pausaDa) { Format-Time $t.pausaDa } else { $null })
            breakEndTime = $(if ($t.pausaA) { Format-Time $t.pausaA } else { $null })
        }
    })
    if ($schedules.Count -gt 0) { Invoke-Api 'PUT' "/operators/$($res.id)/schedules" @{ schedules = $schedules } | Out-Null }
    Write-Ok "Operatore creato: $fullName ($($schedules.Count) giorni di turno)"
}

# ------------------------------------------------------------------ 6. servizi
Write-Step "[6/7] Servizi"
$knownServices = @{}
foreach ($sv in @(Get-ApiList "/services?salonId=$salonId")) { $knownServices["$($sv.name)".ToLowerInvariant()] = $sv.id }
$order = 0
foreach ($sv in @($data.servizi)) {
    $order += 10
    if ($knownServices.ContainsKey("$($sv.nome)".Trim().ToLowerInvariant())) { $skipped.servizi++; continue }
    $res = Invoke-Api 'POST' '/services' @{
        salonId = $salonId; name = "$($sv.nome)".Trim(); description = $null
        defaultPrice = [decimal]$sv.prezzo; defaultDurationMinutes = [int]$sv.durataMinuti
        processingTimeMinutes = (Get-OrDefault $sv.posaMinuti 0)
        bufferTimeMinutes = (Get-OrDefault $sv.riordinoMinuti 0)
        category = (Get-OrNull $sv.categoria); sortOrder = $order
    }
    $created.servizi++

    $targets = if ($sv.operatori -is [string]) { @($operatorIds.Keys) } else { @($sv.operatori | ForEach-Object { "$_".Trim().ToLowerInvariant() }) }
    foreach ($mail in $targets) {
        Invoke-Api 'POST' "/services/$($res.id)/operators" @{ operatorId = $operatorIds[$mail]; customDurationMinutes = $null; customPrice = $null } | Out-Null
        $created.abilitazioni++
    }
}
Write-Ok "Servizi: $($created.servizi) creati, $($skipped.servizi) gia' presenti ($($created.abilitazioni) abilitazioni operatore)"

# ------------------------------------------------------------------ 7. riepilogo
Write-Step "[7/7] Riepilogo"
$detail = Invoke-Api 'GET' "/salons/$salonId"
$front = if ($dotenv['FRONTEND_URL']) { $dotenv['FRONTEND_URL'].TrimEnd('/') } else { 'http://localhost:3000' }
Write-Host ""
Write-Host "========================================================" -ForegroundColor Green
Write-Host "  DATI CARICATI" -ForegroundColor Green
Write-Host "========================================================" -ForegroundColor Green
Write-Host ("  Salone:     {0}  (creato: {1})" -f $s.nome, $(if ($newSalon) { 'si' } else { 'no, esisteva gia' }))
Write-Host ("  Chiusure:   {0} nuove" -f $created.chiusure)
Write-Host ("  Operatori:  {0} nuovi, {1} gia' presenti" -f $created.operatori, $skipped.operatori)
Write-Host ("  Servizi:    {0} nuovi, {1} gia' presenti" -f $created.servizi, $skipped.servizi)
Write-Host ""
if ($detail.joinCode) { Write-Host "  QR / iscrizione clienti:  $front/join/$($detail.joinCode)" }
Write-Host "  Prossimi passi:"
Write-Host "   1. Apri $front, accedi come amministratore e invita il responsabile del salone (area Amministrazione)."
Write-Host "   2. Dal backoffice del salone controlla agenda, orari, listino e stampa il QR code."
Write-Host "   3. Prova una prenotazione da cliente (con un altro account Google)."
exit 0
