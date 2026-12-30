# Guida all'installazione, passo passo

Questa guida applica **7 patch in sequenza** al tuo repository (`iCatello/BeautySalon`). Ogni patch si appoggia alla precedente: **l'ordine conta**. Dopo ognuna ti dico cosa è cambiato, cosa eseguire e cosa devi vedere.

> **Hai già applicato le patch 1–5?** Salta ai punti **6 e 7**: usa la cartella `aggiornamento`, che contiene solo quelle due.

Base di partenza: commit `54c8797` (il tuo «Req 0 - 1», `main` al momento in cui ho clonato il repository). Se `main` è andato avanti, vedi «Se hai modificato il codice nel frattempo» in fondo.

## Prima di cominciare

Servono: **Git**, **.NET SDK 8**, **Node.js 20+**, **Podman Desktop o Docker Desktop**, **PowerShell** (già su Windows).

```powershell
git status                          # deve essere "pulito": niente modifiche non salvate
git branch backup-prima-patch       # copia di sicurezza dello stato attuale
git checkout main
git pull
```

## Metodo veloce (consigliato): script automatico

Metti la cartella `installazione` ricevuta accanto al repository, poi dal repository:

```powershell
powershell -ExecutionPolicy Bypass -File ..\installazione\applica_patch.ps1
```
(Linux/macOS: `bash ../installazione/applica_patch.sh`)

Lo script: controlla che l'albero sia pulito, crea il branch `integrazione-claude`, applica le patch presenti nella cartella (7 in `installazione`, 2 in `aggiornamento`) **una alla volta** facendo un commit per ciascuna, e **si ferma al primo problema** dicendoti quale patch non si applica. Puoi poi eseguire i controlli del passo successivo dopo ogni commit (`git log` ti mostra i 5 commit).

## Metodo manuale

```powershell
git checkout -b integrazione-claude
git apply --whitespace=nowarn ..\installazione\01-fase-0-1-sicurezza.patch
git add -A ; git commit -m "Fasi 0-1: sicurezza e primo accesso admin"
git apply --whitespace=nowarn ..\installazione\02-fase-2-3-disponibilita-prenotazione.patch
git add -A ; git commit -m "Fasi 2-3: disponibilita e prenotazione"
git apply --whitespace=nowarn ..\installazione\03-backoffice-salone.patch
git add -A ; git commit -m "Backoffice salone"
git apply --whitespace=nowarn ..\installazione\04-app-mobile-clienti.patch
git add -A ; git commit -m "App mobile clienti"
git apply --whitespace=nowarn ..\installazione\05-script-avvio.patch
git add -A ; git commit -m "Script di avvio e guida"
git apply --whitespace=nowarn ..\installazione\06-area-admin.patch
git add -A ; git commit -m "Area Admin globale"
git apply --whitespace=nowarn ..\installazione\07-dati-iniziali-e-manutenzione.patch
git add -A ; git commit -m "Dati iniziali, backup e diagnostica"
```
Se `git apply` segnala errori di spazi/fine riga (succede con `core.autocrlf=true` su Windows) aggiungi `--ignore-whitespace`.
Alternativa a ogni patch: lo zip `…-file-modificati.zip` corrispondente, da estrarre sopra il progetto (sovrascrive solo i file cambiati).

---

## Patch 1 · Sicurezza e primo accesso admin
**Cosa cambia:** le API ora richiedono l'accesso e controllano a *quale salone* appartieni; il segreto JWT non ha più valori di ripiego; ruoli letti dal database; password tolte dal codice e dal README; CORS e Swagger ristretti; `.gitignore`; `/users/invite`; accesso admin da `ADMIN_EMAIL`; script `init_env`/`grant_admin`.

**Cosa fare subito dopo:**
1. `beauty_salon_scripts\0_init_env.bat` → crea `.env` con password e segreti casuali.
2. Copia `frontend-web\.env.local.example` in `.env.local` e compila le credenziali Google (`AUTH_SECRET` **diverso** da `JWT_SECRET`).
3. **Cambia la password del database** (quella vecchia è nella cronologia git pubblica) e il `AUTH_SECRET`.
4. Togli dal repository i file di build: `git rm -r --cached --ignore-unmatch "backend/src/**/bin" "backend/src/**/obj" "backend/src/.vs" "*.user" "*.suo"` e commit.

**Come verificare:** `dotnet build backend/src/BeautySalon.sln` senza errori; l'API **non parte** se `Jwt__Secret` manca (è voluto).
Dettagli: `documentazione/FASE_0_1_SICUREZZA_E_PRIMO_ACCESSO.md`.

## Patch 2 · Disponibilità e prenotazione
**Cosa cambia:** motore degli slot corretto (pausa del salone, giorni senza orari, chiusure ricorrenti e 29 febbraio, tempo di posa, buffer, ora legale); creazione appuntamento con le stesse regole e **senza doppioni** (blocco per operatore); limite di annullamento del cliente; prenotazione reale nel sito e pagina «Le mie prenotazioni»; test xUnit.

**Cosa fare:**
1. `dotnet restore backend/src/BeautySalon.sln` (nuova dipendenza `Microsoft.EntityFrameworkCore.Relational`).
2. `dotnet test backend/src/BeautySalon.sln` → 23 test.
3. **Conferma la mia scelta sul tempo di posa** («incluso nella durata, l'operatore è libero»): vedi `documentazione/FASE_2_3_DISPONIBILITA_E_PRENOTAZIONE.md`.

## Patch 3 · Backoffice del salone
**Cosa cambia:** sezioni `/dashboard/salon/…` (agenda, clienti, servizi, operatori, orari e chiusure, QR e impostazioni); clienti gestiti dallo staff; spostamento e ripristino appuntamenti; servizi disattivabili; correzione dell'errore 500 nell'eliminazione di un servizio con storico.

**Cosa fare:** `cd frontend-web && npm install` (nuova libreria `qrcode`).
**Come verificare:** accedi come admin, crea un salone, invita un SalonAdmin, poi dal suo account apri «Gestione salone».
Attenzione: l'interfaccia non l'ho provata in un browser. Dettagli: `documentazione/BACKOFFICE_SALONE.md`.

## Patch 4 · App mobile e accesso da telefono
**Cosa cambia:** cartella `mobile/` (Expo); `POST /api/auth/mobile/login` e `/refresh` (Google e Apple); `DELETE /api/users/me`; limite di richieste sugli accessi; **correzione di un errore 500** quando si assegna un ruolo a un utente già esistente (anche `ADMIN_EMAIL` su un utente già presente).

**Cosa fare:**
1. In Google Cloud Console crea gli ID client **Web, iOS, Android** e mettili in `.env` (`GOOGLE_*_CLIENT_ID`, `APPLE_BUNDLE_ID`).
2. `cd mobile && npm install`, poi copia `.env.example` in `.env`.
3. L'accesso con Google/Apple richiede una *development build*, non Expo Go.
Dettagli e pubblicazione sugli store: `documentazione/APP_MOBILE_CLIENTI.md`.

## Patch 5 · Script di avvio
**Cosa cambia:** `5_primo_avvio`, `6_avvia_app_mobile`, `7_stato_servizi`, `8_ferma_servizi` (+ librerie `.ps1`); opzione `API_BIND` per provare l'app su un telefono; correzioni a `init_env.ps1` (conteneva un errore di sintassi PowerShell) e `grant_admin`; questa guida.

**Cosa fare:** `beauty_salon_scripts\5_primo_avvio.bat` → prepara tutto, avvia database, API e sito, e controlla che rispondano.

## Patch 6 · Area Admin globale
**Cosa cambia:** la pagina `/dashboard/admin`, prima solo un titolo con il resto vuoto, ora ha **panoramica, saloni e utenti con ruoli**: crei un salone, inviti il responsabile, apri il suo backoffice, disattivi/riattivi saloni e utenti, aggiungi o togli ruoli. Non si può disattivare né togliere il ruolo all'ultimo amministratore attivo. Nuove API riservate agli Admin (`/salons/admin/overview`, `/salons/{id}/active`, `/users/{id}/active`, `/users/{id}/roles/{id}`).

**Cosa fare:** ricostruisci i container (`beauty_salon_scripts\2_rebuild_services.bat`). Nessun `npm install` o migrazione nuova.
**Come verificare:** accedi come amministratore → «Dashboard (Admin)»: vedi le schede in alto e le sezioni **Saloni** e **Utenti e ruoli**.

## Patch 7 · Dati iniziali, backup e diagnostica
**Cosa cambia:** `9_carica_dati_iniziali` (salone, orari, chiusure, 2 operatori con turni, 17 servizi, da `dati_iniziali.json`), `10_backup_database`, `11_ripristina_database`, `12_diagnostica`; `primo_avvio` ora suggerisce il passo 9.

**Cosa fare:**
1. Modifica `beauty_salon_scripts\dati_iniziali.json` con i **tuoi** dati (soprattutto le email Google reali degli operatori).
2. `beauty_salon_scripts\9_carica_dati_iniziali.bat` (rilanciabile senza creare doppioni).
3. `beauty_salon_scripts\10_backup_database.bat` per un primo backup.

**Se l'avvio non riesce:** `beauty_salon_scripts\12_diagnostica.bat -ProvaBuild` crea `diagnostica.txt` (senza segreti) con l'errore esatto.
Dettagli: `documentazione/PRIMO_CARICAMENTO_E_MANUTENZIONE.md`.

**Variabili per l'app mobile:** se nel tuo `.env.example` mancano `GOOGLE_WEB_CLIENT_ID`, `GOOGLE_IOS_CLIENT_ID`, `GOOGLE_ANDROID_CLIENT_ID`, `APPLE_BUNDLE_ID` e `API_BIND`, aggiungile al tuo `.env` solo quando ti servono (vedi `documentazione/APP_MOBILE_CLIENTI.md`).

---

## Controllo finale (dopo la patch 7)

| Controllo | Comando | Esito atteso |
|---|---|---|
| Backend compila | `dotnet build backend/src/BeautySalon.sln` | 0 errori |
| Test unitari | `dotnet test backend/src/BeautySalon.sln` | 23 superati |
| Sito compila | `cd frontend-web && npm install && npm run build` | build riuscita |
| App compila | `cd mobile && npm install && npx tsc --noEmit` | nessun errore |
| Tutto avviato | `beauty_salon_scripts\7_stato_servizi.bat` | API e Sito `[OK]` |
| Area Admin | accedi come admin → Dashboard (Admin) | schede Saloni / Utenti e ruoli |
| Dati di partenza | `beauty_salon_scripts\9_carica_dati_iniziali.bat` | «DATI CARICATI» e link QR |

**Migrazioni:** non ce ne sono di nuove, non devi generarne.

## Se qualcosa non va

- **«patch does not apply» / errori di fine riga:** `git config core.autocrlf` (su Windows spesso `true`): riprova con `--ignore-whitespace`, oppure usa gli zip.
- **Conflitti perché hai cambiato i file nel frattempo:** vedi sotto.
- **L'API non parte dopo il cambio password:** il volume del database è stato creato con la vecchia password. Opzioni: `ALTER USER salon_user PASSWORD '<nuova>';` dentro il container, oppure `3_cleanup_compose.bat` rispondendo sì alla pulizia (cancella i dati di prova).
- **Il login Google dà errore:** aggiungi `http://localhost:3000/api/auth/callback/google` tra gli URI di reindirizzamento del client Web.
- **Porta già occupata (3000, 5432, 8085):** chiudi il programma che la usa o cambia la porta in `docker-compose.yml`.

### Se hai modificato il codice nel frattempo
Le patch 1–5 sono state create sul commit `54c8797`; le patch 6–7 sulla patch 5. Il modo più sicuro:
```powershell
git checkout -b integrazione-claude 54c8797      # base esatta
# ... applica le patch come sopra ...
git checkout main
git merge integrazione-claude                    # i conflitti, se ci sono, si risolvono qui
```
