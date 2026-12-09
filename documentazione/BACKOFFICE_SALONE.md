# Backoffice del salone

Branch `feat/backoffice-salone` (da applicare **dopo** i patch delle fasi 0-1 e 2-3).
Accesso: ruoli **SalonAdmin** (solo i propri saloni) e **Admin** (tutti). Un utente con più saloni li sceglie dal menu in alto; la scelta viene ricordata.

## Sezioni (`/dashboard/salon/…`)

| Sezione | Cosa si può fare |
|---|---|
| **Agenda** (`/`) | Giornata con una colonna per operatore, nel fuso del salone. Clic su una cella vuota = nuovo appuntamento a quell'ora. Clic su un appuntamento: segna *Completato* / *Non presentato*, **sposta**, **annulla** (con motivo), **ripristina**. Navigazione giorno precedente/successivo/oggi, filtro «Mostra annullati». |
| **Clienti** | Elenco con ricerca, inserimento manuale (telefono / walk-in, anche senza email), scheda con note private del salone e **storico appuntamenti**. |
| **Servizi** | Listino raggruppato per categoria: prezzo, durata, tempo di posa, riordino, ordine, attivo/disattivo; **operatori abilitati** con durata e prezzo personalizzati. |
| **Operatori** | Anagrafica, ruolo, attivo/non attivo; **turni settimanali** con pausa; **assenze** (ferie, malattia, …). Creando un operatore si crea anche il suo accesso (ruolo Operator). |
| **Orari e chiusure** | Orari di apertura per giorno con pausa; chiusure singole, intervalli e **ricorrenti ogni anno**. |
| **QR e impostazioni** | Dati del salone; regole di prenotazione (preavviso, anticipo massimo, annullamento gratuito, intervallo orari); **QR code** da copiare, scaricare in PNG, stampare e rigenerare. |

Tutte le modifiche si riflettono subito sugli orari proposti ai clienti.

## Modifiche al backend

- **Clienti gestiti dallo staff:** `POST /api/customers` (se l'email esiste già collega il cliente senza toccarne i dati) e `PUT /api/customers/{id}?salonId=`. Se il cliente ha un account proprio lo staff può cambiare solo telefono e note; nome ed email restano suoi. `GET /api/customers` ora restituisce note, presenza di account e numero di appuntamenti.
- **Appuntamenti:** nuovo `POST /api/appointments/{id}/reschedule` (solo staff; mantiene servizi, operatori e durate, blocco anti-doppioni); filtro `customerId`; **riattivare** un appuntamento annullato/non presentato ora ricontrolla le sovrapposizioni (chiude il limite segnalato nelle fasi 2-3).
- **Servizi:** campi `isActive`, `category`, `sortOrder`; i clienti vedono solo i servizi attivi (prima vedevano anche quelli disattivati); ordinamento per posizione.
- **Bug corretto:** eliminare un servizio con storico (anche solo annullato o concluso) dava **errore 500** per il vincolo di chiave esterna. Ora il servizio viene disattivato (risposta 200 con messaggio); si elimina davvero solo se non è mai stato usato; con prenotazioni future attive risponde 409.

## Comportamenti da conoscere

- Come staff si può prenotare **anche fuori orario** (telefono, walk-in): contano solo le sovrapposizioni con altri appuntamenti dello stesso operatore. I clienti online restano vincolati agli orari proposti.
- Aggiungere una **chiusura** o un'**assenza** non annulla gli appuntamenti già presenti: vanno gestiti dall'agenda (l'interfaccia lo segnala).
- Se **nessun giorno** ha orari di apertura, il salone è considerato senza vincoli di apertura e valgono solo i turni degli operatori (l'editor chiede conferma prima di salvare così).
- L'editor di orari e turni gestisce **una fascia per giorno con pausa** (come il modello dati). Se nel database ci sono più righe per lo stesso giorno, ne mostra la prima.
- L'elenco saloni mostra solo quelli **attivi**.
- Le abilitazioni servizio→operatore: se esiste un override, l'editor precompila sia durata sia prezzo; salvando, entrambi diventano personalizzati.
- Gli operatori **non** accedono a queste pagine (solo SalonAdmin/Admin). L'area operatore è un modulo a parte.

## Verifiche

- **API reale su PostgreSQL 16 con il server su un fuso diverso da UTC:** 51 test sul backoffice (servizi, clienti, spostamento, ripristino, permessi tra saloni) + 54 della fase 2 + 86 della fase 1 rieseguiti: **191/191**, nessun errore 500.
- **Funzioni orarie del frontend** (fuso del salone, ora legale, passaggio di mezzanotte): 18 test eseguiti con Node, tutti superati.
- **Frontend:** `tsc`, `eslint` e `next build` senza errori; le sei pagine risultano nel build.
- **Non verificato:** l'interfaccia **non è stata provata in un browser** (qui non c'è). Layout, click sulla griglia dell'agenda, modali e stampa del QR vanno controllati a mano sulla tua macchina; se qualcosa non torna, dimmi cosa vedi e correggo.

## Non incluso

Vista settimanale/mensile dell'agenda, report e statistiche (RF-ADM-06), invio email di invito e di avviso al cliente quando si sposta o annulla, area operatore, area Admin globale (saloni e utenti), importazione clienti.
