# Fasi 0 e 1 – Messa in sicurezza, autenticazione e primo accesso Admin

Verifica del lavoro già svolto + correzione delle mancanze. Tutte le modifiche sono nel branch `fix/fase-0-1-sicurezza`.

## 1. Esito della verifica

**Già fatto bene (nel commit `54c8797`):** JWT Bearer sul backend, policy per ruolo, Swagger solo in sviluppo, CORS limitato alle origini configurate, login Google con NextAuth, creazione automatica di utente e cliente al primo accesso, `.env*` nel `.dockerignore` del frontend, pagine `/dashboard/*` con controllo ruolo lato server, QR e `/join/[code]`.

**Mancanze trovate e corrette:**

| # | Problema | Gravità | Correzione |
|---|---|---|---|
| 1 | Segreto JWT di ripiego scritto nel codice (`dev-fallback-secret-key…`) sia nel backend sia nel frontend, ora **pubblico**: chiunque poteva firmare un token da Admin se la variabile d'ambiente mancava | Critica | Nessun valore di ripiego: il backend **non si avvia** senza `Jwt:Secret` (≥ 32 caratteri), il frontend segnala l'errore |
| 2 | Il ruolo veniva letto dal token (scritto dal frontend) e non c'era alcun controllo per salone: qualunque SalonAdmin poteva modificare **qualsiasi** salone | Critica | I ruoli e i saloni di competenza si leggono dal **database** a ogni richiesta; ogni azione sul salone verifica che l'utente gestisca *quel* salone |
| 3 | `AppointmentsController`, `OperatorsController`, `ServicesController` **senza alcuna protezione**: appuntamenti e dati degli operatori leggibili e modificabili da anonimi | Critica | Autenticazione obbligatoria per default (fallback policy) + controlli di proprietà |
| 4 | Un cliente poteva prenotare a nome di un altro cliente, impostare la caparra, usare servizi/operatori di altri saloni, annullare appuntamenti altrui | Alta | Il cliente prenota solo per sé, caparra decisa dal salone, controlli di coerenza salone/operatore/servizio |
| 5 | `POST /users/sync` anonimo, protetto da un segreto che "falliva aperto" se non configurato, confronto non a tempo costante, stesso segreto di NextAuth | Alta | Ora richiede un token valido; l'email è quella del token (quella nel body è ignorata) |
| 6 | `GET /api/customers` mostrava email e telefono di tutti i clienti a qualsiasi operatore | Alta | Limitato ai clienti dei saloni dell'utente |
| 7 | Il codice QR (`joinCode`) era visibile a chiunque in `GET /salons/{id}` | Media | Visibile solo a chi gestisce il salone |
| 8 | `ADMIN_EMAIL` funzionava solo alla *prima* registrazione dell'utente: se l'utente esisteva già non diventava mai Admin | Media | Bootstrap all'avvio, idempotente (anche per utenti già registrati) |
| 9 | Password del DB in chiaro in `appsettings.json`, `SalonDbContextFactory.cs`, `docker-compose.yml`, README | Media | Rimossa da tutto il codice; letta da `.env` / user-secrets / variabili d'ambiente |
| 10 | Token API valido 24 h e rigenerato con una chiamata al backend a ogni lettura della sessione | Media | Durata 15 min, rinnovato automaticamente; profilo/ruoli riletti ogni 5 min |
| 11 | La pagina di login ignorava `callbackUrl`: dopo la scansione del QR il codice del salone andava perso | Media | Login rispetta `callbackUrl` |
| 12 | Pagina cliente: `salonName`/`city` non esistono nella risposta, "I miei saloni" mostrava nomi vuoti; `JoinedAt` mai valorizzato | Bassa | DTO, tipi e pagina allineati |
| 13 | `.env.example`, `.gitignore` radice, `proxy.ts` (RF-AUTH-08) e inviti staff (RF-AUTH-06) mancanti; Operator senza utente collegato | Media | Aggiunti (vedi sotto) |
| 14 | Residui del template (`/weatherforecast`) e porte del DB/API esposte su tutte le interfacce | Bassa | Corretti; porte legate a `127.0.0.1` |

## 2. Come funziona l'autenticazione

```
Browser ──login Google──▶ NextAuth (frontend)
                              │ firma un token HS256 di 15 min con BACKEND_JWT_SECRET
                              │ (prova SOLO l'identità: email verificata da Google)
                              ▼
                         API .NET
                              │ 1. verifica firma, scadenza, issuer, audience
                              │ 2. UserClaimsTransformation: legge DAL DATABASE ruoli, saloni,
                              │    profilo cliente, operatori collegati; scarta ruoli/claim interni
                              │    presenti nel token
                              │ 3. policy di default: utente autenticato E attivo
                              ▼
                       controller: controlli per ruolo + per salone (ICurrentUser)
```

Un token firmato correttamente ma con claim di ruolo inventati **non** ottiene permessi (verificato nei test).

### Chi può fare cosa

| Risorsa | Admin | SalonAdmin (suo salone) | Operator (suo salone) | Customer |
|---|---|---|---|---|
| Creare salone / invitare utenti / vedere tutti gli utenti | ✔ | – | – | – |
| Modificare salone, orari, chiusure, QR | ✔ | ✔ | – | – |
| Servizi e operatori (creare/modificare) | ✔ | ✔ | – | – |
| Vedere operatori e relativi contatti | ✔ | ✔ | ✔ | – |
| Vedere il listino servizi | ✔ | ✔ | ✔ | ✔ |
| Anagrafica clienti | ✔ | ✔ (suoi saloni) | ✔ (suoi saloni) | – |
| Vedere appuntamenti | tutti | del salone | propri | propri |
| Prenotare | per chiunque | per chiunque nel salone | – | solo per sé |
| Cambiare stato appuntamento | qualsiasi | qualsiasi | Completato / Non presentato (propri) | solo annullare i propri |

## 3. Configurazione

| Variabile | Dove | Descrizione |
|---|---|---|
| `POSTGRES_PASSWORD` | `.env` | Password del DB (solo lettere e numeri) |
| `JWT_SECRET` | `.env` | Segreto condiviso, ≥ 32 caratteri. Diventa `Jwt__Secret` (backend) e `BACKEND_JWT_SECRET` (frontend) |
| `ADMIN_EMAIL` | `.env` | Account Google del primo amministratore |
| `FRONTEND_URL` | `.env` | Origine consentita da CORS e `NEXTAUTH_URL` |
| `AUTH_SECRET`, `AUTH_GOOGLE_ID`, `AUTH_GOOGLE_SECRET` | `frontend-web/.env.local` | NextAuth. `AUTH_SECRET` **deve essere diverso** da `JWT_SECRET` |

Sviluppo senza Docker: `dotnet user-secrets set "Jwt:Secret" "…"` e `"ConnectionStrings:Database"` (vedi README); nel frontend `BACKEND_JWT_SECRET` in `.env.local`.

## 4. Primo accesso come amministratore

**Via consigliata (3 passi):**
1. `beauty_salon_scripts\0_init_env.bat` → crea `.env` con password e segreto casuali e `ADMIN_EMAIL`.
2. Compila `frontend-web/.env.local` (vedi `.env.local.example`).
3. `1_start_podman_compose.bat`, poi accedi con quell'account Google: il backend l'ha già creato come Admin.

**Se l'utente esiste già o l'app è già avviata:** `beauty_salon_scripts\4_grant_admin.bat tua.email@gmail.com` (crea l'utente se manca, riattiva se disattivato, assegna il ruolo; si può rilanciare senza problemi). Su Linux/macOS: `grant_admin.sh` e `init_env.sh`. SQL puro: `beauty_salon_scripts/sql/grant_admin.sql`.

Dopo la concessione **esci e rientra** (il ruolo viene riletto al login e poi ogni 5 minuti).

Dall'area Admin si creano poi gli altri ruoli: `POST /api/users/invite` (Admin) pre-registra un SalonAdmin; il SalonAdmin crea gli operatori e il sistema crea/collega l'utente con ruolo Operator.

## 5. Azioni manuali che restano a te

1. **Cambia la password del database.** Quella vecchia è nella cronologia git, ora pubblica. Con un DB già creato la nuova password non si applica da sola: `podman exec -it beauty-salon-db psql -U salon_user -d salon_db -c "ALTER USER salon_user PASSWORD '<nuova>';"` (oppure ricrea il volume se i dati sono di prova).
2. **Genera un nuovo `AUTH_SECRET`** (`npx auth secret`) distinto da `JWT_SECRET`. Il vecchio fallback era noto: se hai mai usato quel valore, cambialo.
3. Il client secret Google **non risulta nella cronologia git** (cercato `GOCSPX` e i file `.env`); ruotalo solo se lo hai condiviso altrove.
4. **Togli dal repository i file di build e dell'IDE** (243 file tracciati: `bin/`, `obj/`, `.vs/`, `*.user`). Dopo aver aggiunto il `.gitignore` radice:
   ```bash
   git rm -r --cached --ignore-unmatch "backend/src/**/bin" "backend/src/**/obj" "backend/src/.vs" "*.user" "*.suo"
   git commit -m "Rimuove artefatti di build dal repository"
   ```
   (Restano nella cronologia; per ripulirla servirebbe `git filter-repo`, non necessario perché non contengono segreti.)
5. Configura in Google Cloud Console gli URI di reindirizzamento autorizzati per l'ambiente reale.

## 6. Verifiche eseguite

- **Backend:** compilazione 0 errori; avvio reale su PostgreSQL 16 con migrazioni; 86 test HTTP su permessi (anonimo, token con segreto/audience/scadenza errati, `alg=none`, token con ruoli e claim interni falsificati, isolamento tra saloni, cliente vs staff, utente disattivato, inviti, QR, appuntamenti).
- **Frontend:** `tsc` senza errori, `eslint` senza errori, `next build` riuscito con `proxy.ts` registrato.
- **Script:** `init_env.sh` e `grant_admin.sql` provati (idempotenza, riattivazione, input malevolo trattato come testo). **Non eseguiti** in questo ambiente: gli script PowerShell/`.bat` e il flusso con Google reale e Podman: vanno provati sulla tua macchina.

## 7. Cose volutamente non toccate

Logica di disponibilità, orari/chiusure, fusi orari e double booking (fase 2); notifiche; limiti di annullamento; rate limiting; invio email degli inviti. Il motore di disponibilità della fase 2 che hai già scritto non è stato modificato né rivisto in questo giro.
