# Fasi 2 e 3 – Disponibilità, prenotazione sicura e flusso cliente

Branch `fix/fase-2-disponibilita` (da applicare **dopo** il patch delle fasi 0-1).

## 1. Cosa ho trovato nel motore di disponibilità

La conversione locale → UTC con `Salon.TimeZoneId` era già corretta (il bug segnalato nell'analisi iniziale era stato risolto da te). Restavano questi problemi:

| # | Problema | Effetto |
|---|---|---|
| 1 | Orari di apertura: usava `Min(apertura)`/`Max(chiusura)` e **ignorava `BreakStartTime/BreakEndTime`** del salone | Slot offerti durante la pausa pranzo del salone |
| 2 | Salone con orari configurati ma nessuna fascia per quel giorno risultava **aperto** | Slot la domenica o nei giorni di chiusura settimanale |
| 3 | Chiusura ricorrente al 29 febbraio: `new DateOnly(anno, 2, 29)` in anno non bisestile | Eccezione → errore 500 sull'API |
| 4 | Chiusura ricorrente a cavallo d'anno (24/12 – 06/01) | Non scattava mai |
| 5 | `ProcessingTimeMinutes` (posa) ignorato | L'operatore risultava occupato anche mentre il cliente attende |
| 6 | Il buffer di un appuntamento già salvato non era protetto | Il cliente successivo poteva iniziare subito |
| 7 | `ConvertTimeToUtc` su un'ora inesistente (salto ora legale) | Eccezione |
| 8 | Slot allineati all'inizio del turno, non all'orologio | Orari tipo 09:10, 09:25 |
| 9 | Stati che bloccano uno slot diversi tra disponibilità (solo Cancelled) e creazione (Cancelled e NoShow) | Incoerenza |
| 10 | **`POST /appointments` non usava il motore**: un cliente poteva prenotare fuori orario, in chiusura, in assenza, nel passato | Aggira tutte le regole chiamando l'API direttamente |
| 11 | Verifica sovrapposizione e salvataggio non atomici | **Doppia prenotazione** con richieste simultanee |
| 12 | Senza operatore sceglieva il primo *abilitato*, non il primo *disponibile* | Prenotazioni su operatori occupati |

## 2. Regole di tempo (da confermare: punto 1 è una mia scelta)

Un unico codice (`SlotPlanner`) le applica sia al calcolo degli slot sia alla creazione:

1. **Durata** = tempo del cliente in salone per quel servizio.
2. **Posa** = *ultima parte* della durata in cui l'operatore è **libero** (il cliente attende). L'operatore è occupato per `durata − posa` (almeno 1 minuto). *La documentazione del progetto non diceva se la posa è inclusa nella durata o aggiuntiva: ho scelto "inclusa". Se per te è aggiuntiva basta cambiare `SlotPlanner.Ranges`.*
3. **Buffer** = riordino **dopo** il servizio, in cui l'operatore è occupato.
4. **Più servizi**: in sequenza; il successivo inizia dopo la fine del precedente più il suo buffer.
5. **Orari**: l'operatore deve lavorare dentro (turno ∩ apertura salone), senza attraversare pause né chiusure; il cliente deve poter **finire (posa compresa) entro la chiusura**. Il buffer finale può sforare la chiusura.
6. **Griglia**: slot a multipli di `SlotIntervalMinutes` dell'orologio locale.
7. Salone **senza orari di apertura configurati** → nessun vincolo oltre ai turni; **con** orari ma senza fascia per quel giorno → chiuso.

Cambio nell'API: `endUtc` dello slot è ora la fine dell'ultimo servizio **senza** buffer finale e `totalDurationMinutes` coincide (prima includeva il buffer).

## 3. Prenotazione (`IAppointmentBookingService`)

- **Cliente online:** può prenotare solo uno slot che il motore offre in quel momento (stessa funzione, ripetuta *dopo* aver preso il blocco). Per ora tutti i servizi con lo **stesso operatore**; senza operatore viene scelto il primo realmente disponibile.
- **Staff (SalonAdmin/Admin):** può prenotare anche fuori dalla griglia, in pausa, ecc. (telefono, walk-in); **non** può sovrapporsi ad altri appuntamenti dello stesso operatore; può usare operatori diversi per servizio; la caparra la imposta solo lo staff. Le assenze dell'operatore non bloccano lo staff (scelta consapevole).
- **Anti doppia prenotazione:** transazione + `pg_advisory_xact_lock` per operatore (in ordine di Id, niente deadlock), dentro la strategia di retry di EF. Provato con 20 richieste simultanee sullo stesso slot: 1 creata, 19 rifiutate (409).
- L'operatore deve essere attivo, del salone e **abilitato al servizio** (prima, senza abilitazione, si usava un valore di default).
- Annullamento da parte del cliente: consentito solo fino a `FreeCancellationHours` prima dell'inizio (poi 409 con invito a chiamare il salone). Lo staff annulla sempre.
- L'elenco appuntamenti è ordinato per data dell'appuntamento (prima per data di creazione).

## 4. Frontend

- **Prenotazione:** pulsante «Completa Prenotazione» ora salva davvero; conferma a video; errori leggibili (slot preso da altri → orari ricaricati). Orari mostrati nel **fuso del salone**, non del browser.
- **Nuova pagina `/dashboard/customer/appointments`:** prossime e storico, annullamento con conferma e messaggio d'errore del limite.
- Collegamento dalla dashboard cliente.

## 5. Test

- **Backend, API reale su PostgreSQL 16:** 54 test sulla fase 2 (fuso/ora legale a cavallo del cambio, pausa del salone, posa e buffer, rifiuto di POST fuori slot, chiusure singole/ricorrenti/29 febbraio, scelta automatica operatore, concorrenza, annullamento, limite) + 86 della fase 1 rieseguiti come regressione: tutti superati, nessun errore 500.
- **Unit test (nuovo progetto `backend/tests/BeautySalon.Application.Tests`, xUnit):** 23 test su fusi/ora legale/chiusure ricorrenti e sul pianificatore. Qui non potevo scaricare xUnit: li ho eseguiti con un runner minimale sugli stessi file, 23/23. **Lancia `dotnet test backend/src/BeautySalon.sln`** sulla tua macchina.
- **Frontend:** `tsc`, `eslint` e `next build` senza errori.

## 6. Cose da sapere / limiti

- `Application.csproj` ora referenzia `Microsoft.EntityFrameworkCore.Relational` (stessa versione): serve un `dotnet restore`.
- `ISalonDbContext` espone ora `Database` e `ChangeTracker` (già presenti in `SalonDbContext`).
- **Riattivare un appuntamento annullato** (stato da Cancelled a Confirmed, solo staff) non ricontrolla le sovrapposizioni: possibile doppio impegno.
- Il blocco anti-doppia prenotazione è applicativo (advisory lock): scritture dirette sul DB lo aggirano. Un vincolo di esclusione a livello di database richiederebbe di duplicare lo stato dell'appuntamento sulle righe.
- Un cliente con servizi eseguiti da operatori diversi in sequenza (RF-DISP-05) non è ancora supportato online.
- Non fatto in questo giro: notifiche email, riprogrammazione, area operatore e backoffice SalonAdmin (calendario, clienti, gestione orari), report.
