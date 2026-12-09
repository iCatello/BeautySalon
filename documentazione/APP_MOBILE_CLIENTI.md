# App mobile per i clienti (Android e iOS)

Cartella `mobile/` · React Native con **Expo (SDK 58)** e TypeScript: un solo codice per Android e iOS.
Branch `feat/app-mobile-clienti` (da applicare **dopo** i patch fasi 0-1, fasi 2-3 e backoffice).

## Cosa fa l'app

| Schermata | Funzioni |
|---|---|
| **Accesso** | Continua con **Google** (Android e iOS) e con **Apple** (iOS). Nessuna password. |
| **Home** | Saluto, prossimo appuntamento, elenco dei propri saloni con «Prenota», pulsante per aggiungere un salone. |
| **Aggiungi salone** | Scansione del **QR code** del salone (fotocamera) oppure inserimento manuale del codice. Funziona anche da link `…/join/<codice>`. |
| **Prenota** | Servizi (anche più di uno) → giorno → operatore (facoltativo) → orario → riepilogo → conferma. Orari mostrati nel **fuso del salone**. Se lo slot viene preso da un altro cliente, l'app lo segnala e ricarica gli orari. |
| **Prenotazioni** | Prossime e storico, annullamento con conferma (rispetta il limite di ore del salone). |
| **Profilo** | Nome, cognome, telefono; esci; **elimina account** (doppia conferma). |

Le regole di disponibilità sono le stesse del sito: l'app non le duplica, le chiede al server.

## Come avviene l'accesso (importante per la sicurezza)

```
App ──Google/Apple SDK──▶ ID token (firmato dal provider)
App ──POST /api/auth/mobile/login──▶ API verifica firma con le chiavi pubbliche del provider,
                                     destinatario (i nostri client ID), scadenza, email verificata
API ──▶ access token (15 min) + refresh token (30 giorni), salvati nel Keychain/Keystore (SecureStore)
App ──Authorization: Bearer ──▶ API   (al 401 rinnova da sola, una richiesta alla volta)
```

- Il **segreto di firma dei token non è mai nell'app**: l'app non può fabbricare token.
- Il refresh token ha un destinatario diverso dall'access token: non vale come access token e viceversa. Il rinnovo ricontrolla che l'utente sia attivo e non eliminato.
- Gli ID token sono verificati con le chiavi pubbliche del provider (in cache 6 ore, riletta se la chiave non si trova, al massimo ogni 5 minuti).
- Endpoint di accesso con **limite di richieste per IP** (20/min, configurabile con `RateLimit:AuthPerMinute`). Dietro un reverse proxy va configurato l'inoltro dell'IP reale.
- Un account **solo staff** non può usare l'app (si usa il backoffice sul sito).

## Modifiche al backend

- `POST /api/auth/mobile/login` e `POST /api/auth/mobile/refresh` (pubblici, con limite di richieste).
- `DELETE /api/users/me`: elimina l'account (richiesto da App Store e Google Play e dal GDPR). Annulla gli appuntamenti futuri, anonimizza il cliente (nome, email, telefono, note), disattiva l'accesso e libera l'email; lo **storico resta al salone senza dati personali**. Gli account con ruolo di gestione non si auto-eliminano (409).
- Servizio condiviso `IUserProvisioningService` (stessa logica di primo accesso per sito e app).
- Configurazione: `Auth:Google:ClientIds`, `Auth:Apple:ClientIds` (vuoti = provider disattivato); variabili in `.env.example` e `docker-compose.yml`.
- **Bug corretto (esisteva già):** invitare come SalonAdmin una persona *già registrata* (ad es. un cliente), creare un operatore con l'email di un utente esistente, o impostare `ADMIN_EMAIL` su un utente già esistente dava errore 500 e, nell'ultimo caso, **impediva l'avvio dell'API**. Causa: aggiungere una riga alla collezione di un'entità già caricata fa credere a EF che la riga esista già. Corretto in tre punti e coperto da test.

## Configurazione (da fare una volta)

1. **Google Cloud Console → Credenziali:** crea tre ID client OAuth: *Web* (è lo stesso di `AUTH_GOOGLE_ID` del sito), *iOS* (con il bundle id `com.beautysalon.app`) e *Android* (package `com.beautysalon.app` + impronta SHA-1 del certificato di firma).
2. **Backend (`.env`):** `GOOGLE_WEB_CLIENT_ID`, `GOOGLE_IOS_CLIENT_ID`, `GOOGLE_ANDROID_CLIENT_ID`, `APPLE_BUNDLE_ID=com.beautysalon.app`.
3. **App (`mobile/.env`, da `.env.example`):** `EXPO_PUBLIC_API_URL` e i tre `EXPO_PUBLIC_GOOGLE_*_CLIENT_ID`. Sono valori pubblici: non metterci segreti.
4. **Apple:** nell'Apple Developer account abilita *Sign in with Apple* per l'App ID `com.beautysalon.app`.
5. **API raggiungibile dal telefono:** in produzione serve **HTTPS** su un dominio pubblico (il backend accetta le origini del sito, l'app non usa CORS).

Se vuoi un altro identificativo al posto di `com.beautysalon.app`, cambialo in `mobile/app.json` (`ios.bundleIdentifier`, `android.package`) e in `APPLE_BUNDLE_ID`/client ID Google.

## Provarla

```bash
cd mobile
npm install
cp .env.example .env     # compila i valori
npx expo start
```

**Accesso con Google e Apple non funziona in Expo Go**: servono i moduli nativi, quindi una *development build* (`npx eas build --profile development`) o `npx expo run:android` / `run:ios`. Per iOS serve un Mac con Xcode (o EAS Build). Dall'emulatore Android l'API sul tuo computer è `http://10.0.2.2:8085/api`.

## Pubblicazione sugli store

Già a posto: eliminazione account in app (App Store 5.1.1(v)), *Sign in with Apple* presente quando si offre Google (4.8), testo del permesso fotocamera in italiano, nessun tracciamento.
Da preparare tu: **informativa privacy con URL pubblico** (obbligatoria su entrambi gli store), scheda «Sicurezza dei dati» di Google Play e «Privacy dell'app» di App Store, **icona e splash** (ora ci sono quelli di esempio di Expo in `mobile/assets/`), screenshot, account sviluppatore (Apple 99 $/anno, Google 25 $ una tantum), build con `eas build`.

## Verifiche eseguite

- **Backend (API reale su PostgreSQL, server su fuso diverso da UTC, provider OpenID simulato con chiavi RSA vere):** 56 test sull'accesso mobile — token Google/Apple validi con ciascun client ID; rifiuto di firma falsa, destinatario o emittente sbagliato, scaduto, email non verificata, senza email, `alg=none`, confusione di algoritmo HS256; rinnovo (access ≠ refresh, firma/scadenza errate, utente disattivato o eliminato); prenotazione con le stesse regole del sito; eliminazione account (annullamento futuri, anonimizzazione, storico conservato, slot liberato, nuova registrazione con la stessa email); limite di richieste → 429. Più la regressione completa: **247/247** (86 sicurezza + 54 disponibilità + 51 backoffice + 56 app).
- **App:** `tsc` senza errori; bundle di produzione generato per **Android** e **iOS** (Hermes).
- **Non verificato (qui non ci sono dispositivi, emulatori né account Google/Apple):** esecuzione dell'app su telefono, login reale con Google e Apple, fotocamera/QR, layout e usabilità. Va provata su Android e iOS reali. Punti da guardare con attenzione: gli orari nel fuso del salone (usano `Intl` del motore Hermes), il comportamento della tastiera nei campi, il flusso di accesso Google sui due sistemi.

## Non incluso

Notifiche push e promemoria (richiedono il modulo notifiche lato server), riprogrammazione da parte del cliente, modalità scura, più lingue, funzionamento offline, prenotazione con operatori diversi in sequenza.
