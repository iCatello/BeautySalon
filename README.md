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

## 🚀 Configurazione ed Avvio

### 1. Database (PostgreSQL)

Assicurati che un'istanza di PostgreSQL sia in esecuzione. Di default la stringa di connessione in `backend/src/BeautySalon.Api/appsettings.json` punta a:

```
Host=localhost;Port=5432;Database=salon_db;Username=salon_user;Password=SuperSecretPassword2026!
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

### 4. Docker / Podman & Script Automatici

Nella cartella `beauty_salon_scripts/` trovi 3 script `.bat` pronti all'uso per gestire l'intero stack con Podman (o Docker):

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
| `/api/Users` | Gestione utenti e accessi RBAC |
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
