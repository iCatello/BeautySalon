# 💇‍♀️ Beauty Salon Management System

Sistema modulare di gestione per saloni di bellezza e centri estetici, strutturato con architettura Clean Architecture (.NET 8) nel backend e frontend moderno in Next.js / React.

---

## 📑 Indice

- [Architettura del Progetto](#-architettura-del-progetto)
- [Stack Tecnologico](#-stack-tecnologico)
- [Funzionalità Principali](#-funzionalità-principali)
- [Prerequisiti](#-prerequisiti)
- [Configurazione ed Avvio](#-configurazione-ed-avvio)
  - [1. Database (PostgreSQL)](#1-database-postgresql)
  - [2. Backend (.NET 8 Web API)](#2-backend-net-8-web-api)
  - [3. Frontend (Next.js)](#3-frontend-nextjs)
  - [4. Docker / Podman](#4-docker--podman)
- [Documentazione API (Swagger)](#-documentazione-api-swagger)
- [Struttura delle Cartelle](#-struttura-delle-cartelle)

---

## 🏛 Architettura del Progetto

Il backend adotta i principi della **Clean Architecture** (Onion/Hexagonal Architecture) con pattern **CQRS** e **MediatR**:

- **Domain**: Entità core del dominio di business (`Salon`, `Customer`, `Operator`, `Service`, `Appointment`, `Users`, `Role`, `WorkingSchedule`), Value Objects, enum ed eccezioni di dominio.
- **Application**: Logica applicativa, interfacce verso la persistenza (`ISalonDbContext`), comandi e query MediatR, DTO e validazioni.
- **Infrastructure**: Implementazione di EF Core su **PostgreSQL** (`SalonDbContext`), migrazioni, configurazioni Fluent API e persistenza dei dati.
- **Api**: Endpoint RESTful esposti tramite Controller ASP.NET Core, documentazione Swagger/OpenAPI e gestione middleware/CORS.

---

## 🛠 Stack Tecnologico

### **Backend**
- **Framework:** .NET 8 (C#)
- **Database ORM:** Entity Framework Core 8 / Npgsql (PostgreSQL)
- **Pattern:** Clean Architecture, CQRS, MediatR, Repository/Unit-of-Work tramite `ISalonDbContext`
- **Documentazione API:** Swagger / OpenAPI
- **Container:** Dockerfile multi-stage (rootless Alpine Linux)

### **Frontend**
- **Framework:** Next.js 16 (App Router / Webpack)
- **Libreria UI:** React 19, Tailwind CSS v4, Lucide React
- **State Management & Fetching:** Zustand, TanStack React Query v5, Axios
- **Autenticazione:** NextAuth.js v5 (Auth.js)

---

## ✨ Funzionalità Principali

- 🏢 **Multi-Salon / Saloni**: Gestione anagrafica saloni e relative impostazioni.
- 👥 **Clienti (`Customers`)**: Gestione anagrafiche clienti e collegamenti specifici con saloni (`CustomerSalon`).
- ✂️ **Operatori (`Operators`)**: Anagrafica staff, orari lavorativi (`WorkingSchedule`), assenze/ferie (`OperatorAbsence`) e competenze per servizio (`OperatorService`).
- 💅 **Trattamenti & Servizi (`Services`)**: Catalogazione servizi offerti con prezzi e durate.
- 📅 **Appuntamenti & Disponibilità (`Appointments` & `Availability`)**:
  - Calcolo slot e disponibilità orarie per operatore e servizio.
  - Creazione, tracciamento e gestione appuntamenti con dettagli multipli (`AppointmentItem`).
- 🔐 **Autenticazione & RBAC**: Gestione utenti di sistema (`Users`), ruoli (`Role`) e autorizzazioni utente (`UserRole`).

---

## 👥 Modello dei Ruoli e Permessi (RBAC)

Il sistema implementa una gestione dei permessi basata su 4 ruoli distinti:

| # | Ruolo | Nome Sistema | Ambito / Scope | Responsabilità e Funzionalità Chiave |
|---|---|---|---|---|
| **1** | **Amministratore di Sistema** | `Admin` | Globale (Cross-salon) | • Configurazione globale e censimento di tutti i saloni.<br>• Creazione e abilitazione degli amministratori di salone.<br>• Supervisione e configurazione di operatori, servizi e appuntamenti a livello globale.<br>• Gestione utenti, ruoli e monitoraggio della piattaforma. |
| **2** | **Amministratore di Salone** | `SalonAdmin` | Singolo Salone (`SalonId`) | • Definizione del catalogo servizi del salone (nome, costo, durata/tempo impiegato, tempi di posa e buffer).<br>• Definizione orari di apertura e chiusura del salone.<br>• Gestione anagrafica operatori della propria sede.<br>• Pianificazione turni e orari di lavoro per singolo operatore (`WorkingSchedule`), gestione ferie/assenze.<br>• Assegnazione delle competenze servizi-operatore (`OperatorService`).<br>• Visualizzazione, inserimento e gestione degli appuntamenti di tutti gli operatori del salone. |
| **3** | **Operatore del Salone** | `Operator` | Singolo Operatore | • Accesso alla propria agenda e calendario personale.<br>• Visualizzazione, presa in carico e avanzamento dei propri appuntamenti.<br>• Consultazione dello storico clienti assegnati. |
| **4** | **Utente / Cliente Finale** | `Customer` | Pubblico / Profilo Cliente | • Ricerca e consultazione del catalogo saloni e listino servizi.<br>• Verifica disponibilità slot liberi in tempo reale.<br>• Prenotazione appuntamenti in autonomia:<br>&nbsp;&nbsp;– Scelta facoltativa dell'operatore preferito (oppure assegnazione automatica in base alla prima disponibilità).<br>• Storico e stato delle proprie prenotazioni con eventuale cancellazione/riprogrammazione. |

---

## 📋 Prerequisiti

Assicurati di avere installato:
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) (versione 20 o superiore) e `npm`
- [PostgreSQL](https://www.postgresql.org/) (locale o via container Docker)
- [Docker](https://www.docker.com/) o [Podman](https://podman.io/) (opzionale)

---

## ⚡ Avvio rapido (Windows)

```bat
beauty_salon_scripts\5_primo_avvio.bat      :: prepara le impostazioni, avvia database + API + sito e controlla che rispondano
beauty_salon_scripts\6_avvia_app_mobile.bat :: prepara e avvia l'app mobile (Expo)
beauty_salon_scripts\7_stato_servizi.bat    :: stato di container, API e sito
beauty_salon_scripts\8_ferma_servizi.bat    :: ferma i servizi mantenendo i dati
beauty_salon_scripts\9_carica_dati_iniziali.bat :: carica salone, operatori e servizi di partenza da dati_iniziali.json
beauty_salon_scripts\10_backup_database.bat / 11_ripristina_database.bat :: backup e ripristino
beauty_salon_scripts\12_diagnostica.bat   :: raccoglie le informazioni per capire perche' qualcosa non parte
```

Amministrazione globale, caricamento dati e manutenzione: [`documentazione/PRIMO_CARICAMENTO_E_MANUTENZIONE.md`](documentazione/PRIMO_CARICAMENTO_E_MANUTENZIONE.md).

Installazione delle modifiche passo passo: [`documentazione/GUIDA_INSTALLAZIONE_PASSO_PASSO.md`](documentazione/GUIDA_INSTALLAZIONE_PASSO_PASSO.md).

## 🚀 Configurazione ed Avvio

### 0. Segreti e primo accesso come Amministratore

Nel repository **non ci sono password né segreti**: si configurano in locale.

1. **Genera il file `.env`** (password DB, segreto dei token API, email dell'amministratore):
   ```bat
   beauty_salon_scripts\0_init_env.bat
   ```
   (Linux/macOS: `./beauty_salon_scripts/init_env.sh tua.email@gmail.com`). Il file `.env` è ignorato da git.
2. **Frontend:** copia `frontend-web/.env.local.example` in `frontend-web/.env.local` e compila `AUTH_SECRET`, `AUTH_GOOGLE_ID`, `AUTH_GOOGLE_SECRET`.
3. **Avvia** lo stack e accedi con l'account Google indicato in `ADMIN_EMAIL`: l'app lo crea e gli assegna il ruolo **Admin**.
4. Se l'utente esisteva già (o per un recupero d'emergenza) usa `beauty_salon_scripts\4_grant_admin.bat tua.email@gmail.com`.

Dettagli, variabili e controlli: [`documentazione/FASE_0_1_SICUREZZA_E_PRIMO_ACCESSO.md`](documentazione/FASE_0_1_SICUREZZA_E_PRIMO_ACCESSO.md).

---

### 1. Database (PostgreSQL)

Assicurati che un'istanza di PostgreSQL sia in esecuzione. La stringa di connessione in `backend/src/BeautySalon.Api/appsettings.json` **non contiene la password**: forniscila con una variabile d'ambiente o con user-secrets:

```bash
cd backend/src/BeautySalon.Api
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Port=5432;Database=salon_db;Username=salon_user;Password=<la-tua-password>"
dotnet user-secrets set "Jwt:Secret" "<stesso valore di BACKEND_JWT_SECRET del frontend, min 32 caratteri>"
dotnet user-secrets set "ADMIN_EMAIL" "tua.email@gmail.com"
```

> **Nota:** All'avvio dell'API, il sistema esegue automaticamente `Database.MigrateAsync()` per applicare le migrazioni esistenti e creare le tabelle necessarie.

---

### 2. Backend (.NET 8 Web API)

1. Naviga nella cartella del progetto backend:
   ```bash
   cd backend/src/BeautySalon.Api
   ```

2. Ripristina i pacchetti NuGet:
   ```bash
   dotnet restore
   ```

3. Avvia l'applicazione:
   ```bash
   dotnet run
   ```

L'API sarà disponibile all'indirizzo configurato (di default `http://localhost:5000` / `https://localhost:5001` o porta definita in `launchSettings.json`).

---

### 3. Frontend (Next.js)

1. Spostati nella cartella del frontend:
   ```bash
   cd frontend-web
   ```

2. Installa le dipendenze:
   ```bash
   npm install
   ```

3. Avvia il server di sviluppo Next.js:
   ```bash
   npm run dev
   ```

L'applicazione web sarà accessibile all'indirizzo [http://localhost:3000](http://localhost:3000).

---

### 3b. App mobile per i clienti

La cartella `mobile/` contiene l'app Android e iOS (React Native con Expo). Istruzioni, configurazione dell'accesso con Google/Apple e pubblicazione negli store: [`documentazione/APP_MOBILE_CLIENTI.md`](documentazione/APP_MOBILE_CLIENTI.md).

### 4. Docker / Podman & Script Automatici

Nella cartella `beauty_salon_scripts/` trovi gli script `.bat` pronti all'uso per gestire l'intero stack con Podman (o Docker). Prima del primo avvio esegui `0_init_env.bat`; `4_grant_admin.bat` concede il ruolo Admin a un account Google.

1. **`beauty_salon_scripts\1_start_podman_compose.bat`**: Avvia l'infrastruttura completa in background (`podman compose up -d`) con Postgres, Backend (.NET 8 su porta `8085`) e Frontend (Next.js su porta `3000`).
2. **`beauty_salon_scripts\2_rebuild_services.bat`**: Ricompila da zero (`--no-cache`) le immagini di Backend e Frontend e ricrea i container.
3. **`beauty_salon_scripts\3_cleanup_compose.bat`**: Arresta e rimuove container e reti, chiedendo facoltativamente se ripulire anche i dati persistenti del DB (`-v`).

In alternativa da terminale:
```bash
# Avvio con podman compose / docker compose dalla root:
podman compose -f docker-compose.yml up -d
```

---

## 📖 Documentazione API (Swagger)

Una volta avviato il backend, la documentazione interattiva Swagger UI è disponibile all'indirizzo:

- **Swagger UI:** `http://localhost:<PORTA>/swagger`

Principali controller esposti:
| Controller | Scopo |
|---|---|
| `/api/Salons` | Gestione saloni |
| `/api/Customers` | Anagrafiche e storico clienti |
| `/api/Operators` | Operatori, orari e competenze |
| `/api/Services` | Listino trattamenti e listino prezzi |
| `/api/Availability` | Verifica disponibilità fasce orarie |
| `/api/Appointments` | Prenotazione e ciclo di vita appuntamenti |
| `/api/Users` | Profilo utente, sincronizzazione al login, inviti e ruoli RBAC |
| `/api/Health` | Health check applicativo |

---

## 📂 Struttura delle Cartelle

```text
BEAUTY_SALON/
├── backend/
│   ├── Dockerfile
│   └── src/
│       ├── BeautySalon.sln
│       ├── BeautySalon.Api/             # Entry point REST API & Controller
│       ├── BeautySalon.Application/     # CQRS, MediatR, DTOs, Interfacce
│       ├── BeautySalon.Domain/          # Entità di dominio, Enums, Regole di business
│       └── BeautySalon.Infrastructure/  # EF Core, PostgreSQL, Migrazioni
├── frontend-web/                        # Applicazione Next.js 16 / React 19
│   ├── package.json
│   ├── next.config.ts
│   └── ...
└── README.md                            # Questo file
```
