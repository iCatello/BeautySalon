# Area Admin, primo caricamento dati e manutenzione

## 1. Area Admin (`/dashboard/admin`)
Prima era solo un titolo con una pagina vuota. Ora (visibile solo agli amministratori):

- **Panoramica:** saloni attivi, saloni senza responsabile, utenti, clienti.
- **Saloni:** tutti, anche disattivati, con numero di operatori/servizi/clienti e responsabili. Da qui: **crea un salone**, **invita il responsabile** (email dell'account Google: ottiene il ruolo al primo accesso), **Gestisci** (apre il backoffice di quel salone), **disattiva/riattiva** (sparisce dall'elenco pubblico e non riceve prenotazioni; i dati restano).
- **Utenti e ruoli:** ricerca e filtro per ruolo, aggiungi o togli ruoli (amministratore, responsabile, operatore), attiva/disattiva un utente, invita nuove persone.
- **Protezioni:** non si può disattivare né togliere il ruolo all'**ultimo amministratore attivo**, né a se stessi.

Nuove API (solo Admin): `GET /api/salons/admin/overview`, `PUT /api/salons/{id}/active`, `PUT /api/users/{id}/active`, `DELETE /api/users/{id}/roles/{idRuolo}`; `GET /api/users` ora include l'id dei ruoli.

## 2. Primo caricamento dei dati

**Prerequisito:** servizi avviati (`5_primo_avvio.bat`) e amministratore creato (`ADMIN_EMAIL` nel `.env`).

1. Apri `beauty_salon_scripts\dati_iniziali.json` e **sostituisci gli esempi con i tuoi dati**: nome e indirizzo del salone, le **email Google reali** dei due operatori, gli orari, i prezzi. Il file contiene già: orari martedì–sabato con pausa pranzo, chiusure per le festività fisse (si ripetono ogni anno), 2 operatori con turni, **17 servizi** in 5 categorie (Capelli, Mani e piedi, Viso, Epilazione, Benessere) con durate, tempi di posa e riordino.
2. Esegui `beauty_salon_scripts\9_carica_dati_iniziali.bat`.

Lo script **controlla tutto il file prima di creare qualsiasi cosa** (orari, pause, date, email, riferimenti tra servizi e operatori) e, se trova errori, li elenca e si ferma. Poi crea tramite l'API (stesse regole dell'app): salone con regole di prenotazione, orari, chiusure, operatori (con il loro accesso) e turni, servizi e abilitazioni.

**Si può rilanciare:** il salone si riconosce dal nome, gli operatori dall'email, i servizi dal nome; se il salone esiste non tocca orari e impostazioni, aggiunge solo ciò che manca (utile per aggiungere un servizio nel file e rilanciare). Alla fine stampa il link di iscrizione clienti (il QR).

Se le email degli operatori sono di esempio (`@example.com`) lo script avvisa e chiede conferma (`-Yes` per saltarla): con quelle email nessuno potrebbe accedere come operatore.

Operatori e relativi turni: `Sara` e `Giulia` nell'esempio. Per un solo operatore o per più di due basta togliere o aggiungere voci in `operatori` e nei servizi.

## 3. Altri script

| Script | A cosa serve |
|---|---|
| `10_backup_database.bat` | Salva il database in `backup\salon_db_AAAAMMGG_hhmmss.sql`; tiene gli ultimi 14 (`-Mantieni 30` per cambiare). **Copia la cartella anche su un altro disco o nel cloud.** |
| `11_ripristina_database.bat` | Ripristina da un backup (scelta da elenco, `-Ultimo` o `-File`). Chiede di scrivere RIPRISTINA, **fa prima un backup di sicurezza** dello stato attuale, ferma API e sito, ripristina, riavvia. |
| `12_diagnostica.bat` | Crea `diagnostica.txt` con versioni, impostazioni (**senza segreti**), porte, stato dei container e ultime righe dei registri. Con `-ProvaBuild` prova anche a costruire le immagini e salva gli errori: è lo strumento da usare se l'avvio fallisce (come il codice 127), e il file si può allegare a una richiesta di aiuto. |

Consiglio: esegui un backup **prima di ogni aggiornamento** e prima di cambiare la password del database.

## 4. Verifiche eseguite
- **API reale su PostgreSQL:** 49 test sull'area Admin (permessi, panoramica, attivazione, ruoli, protezioni sull'ultimo admin, salone disattivato non prenotabile).
- **Caricamento dati:** primo caricamento completo e verificato nel database; rilancio senza doppioni; 14 tipi di file errato respinti prima di creare nulla; accenti arrivati intatti; salone esistente non alterato; orari prenotabili risultanti controllati (martedì 09:00–18:15 per Taglio donna, nessuno slot in pausa o a cavallo, lunedì e domenica chiusi, chiusure di Natale, Santo Stefano, Capodanno ed Epifania rispettate, Colore da 90 minuti a 55 €).
- **Backup/ripristino:** dati cancellati e ripristinati identici; file non valido rifiutato; conservazione degli ultimi N.
- **Script PowerShell:** eseguiti con PowerShell 7 su Linux e un finto motore di container. Non provati con il tuo Podman/Docker né su Windows PowerShell 5.1: se uno script si comporta in modo strano, lancia `12_diagnostica.bat` e inviami il file.
