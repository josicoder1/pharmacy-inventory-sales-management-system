# PharmaCare — Pharmacy Inventory & Sales Management System

Web-based pharmacy inventory, purchasing, FEFO batch tracking, counter POS sales, returns, stocktake, and reporting system built with **ASP.NET Core Web API (.NET 8)**, **React**, and **Microsoft SQL Server**.

## Project Documents
- `SRS_Pharmacy_Inventory_and_Sales_Management_System_v3.pdf` — Software Requirements Specification v3.0 (32 user stories, 17 business rules)
- `Deliverable_2_Logical_Schema_Data_Dictionary.pdf` — 24-table Logical Schema, Constraints & Data Dictionary v2.0
- `BACKEND_TRACKER.md` — Team implementation checklist (`[ ]` / `[x]`)
- `docs/TEAM_PROMPTS.md` — Collaborator prompts and Git branch assignments

## Team & Module Ownership
| Member | Branch | Responsibility |
| :--- | :--- | :--- |
| **Yoseph Tadesse** (Lead) | `feat/m1-auth-settings-audit` | Phase 0 Schema + Auth, Users, Settings, Audit (`US-01`, `02`, `20`, `29`, `30`) |
| **Oliad Dandena Lamesa** | `feat/m2-master-data-search` | Categories, Medicines, Suppliers, Search (`US-03`, `04`, `05`, `07`) |
| **Pawlos Diriba** | `feat/m3-purchasing-receiving` | Purchase Orders, Approval, Stock Receiving (`US-06`, `21`, `22`, `23`) |
| **Borifan Dabasa Erkisa** | `feat/m4-sales-pos-returns` | Sales POS, FEFO, Payments, Cancellations, Returns (`US-11`–`14`, `24`–`27`) |
| **Sinishaw Bezabih** | `feat/m5-stock-alerts-reports` | Adjustments, Stocktake, Movements, Alerts, Reports, Dashboard (`US-08`–`10`, `15`–`19`, `28`, `31`, `32`) |

## Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Microsoft SQL Server (LocalDB, SQL Server Express, or Docker SQL Server)
- EF Core CLI (`dotnet tool install --global dotnet-ef`)

## Backend Setup & Run Instructions
1. **Navigate to the API project:**
   ```bash
   cd backend/PharmaCare.API
   ```
2. **Configure local secrets (never commit `appsettings.Development.json`):**
   ```bash
   cp appsettings.Development.json.example appsettings.Development.json
   ```
   Update `ConnectionStrings:DefaultConnection` and set a strong 32+ character `Jwt:Key` (or use `dotnet user-secrets set "Jwt:Key" "..."`).
3. **Apply the checked-in initial EF Core migration (from `backend/PharmaCare.API`):**
   ```bash
   dotnet ef database update
   ```
   To review the generated SQL before applying it:
   ```bash
   dotnet ef migrations script 0 InitialCreate --output InitialCreate.sql
   ```
   Later schema changes should use a new named migration instead of recreating `InitialCreate`.
4. **Run the API & open Swagger:**
   ```bash
   ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5000 dotnet run
   ```
   Browse to `http://localhost:5000/swagger` (or check `GET /api/health`).

## Frontend Setup & Run Instructions
1. **Prerequisites:** Node.js 18+ and npm.
2. **Navigate to the frontend project and install dependencies:**
   ```bash
   cd frontend
   npm install
   ```
3. **Optional environment config:**
   By default, the client connects to `http://localhost:5000`. To override it:
   ```bash
   cp .env.example .env
   ```
   and update `VITE_API_BASE_URL`.
4. **Run the development server:**
   ```bash
   npm run dev
   ```
   Browse to `http://localhost:5173`.
5. **Typecheck & production build:**
   ```bash
   npm run typecheck && npm run build
   ```

## Trackers
- `BACKEND_TRACKER.md` — Backend implementation & verification checklist (`US-01`–`US-32`)
- `FRONTEND_TRACKER.md` — Frontend implementation & verification checklist (`US-01`–`US-32`)

## Implemented API foundation
- `POST /api/auth/login`, authenticated logout, and change password
- Medicine listing/search, role-filtered availability, create/update, and soft deactivation
- `POST /api/sales` with transactional FEFO allocation, VAT on the discounted subtotal, prescription validation, discount approval, and payment checks
- Swagger's **Authorize** button accepts the `Bearer` JWT returned by login

The feature checklist in `BACKEND_TRACKER.md` remains the source of truth for endpoints not yet implemented and for end-to-end acceptance verification.

## Backend tests
Run the API and SQLite-backed sales rule tests from `backend/`:
```bash
dotnet test PharmaCare.sln
```
The test project uses the system SQLite native library. On Debian/Ubuntu, install `libsqlite3-dev` if `libsqlite3.so` is unavailable.

## Seeded Demo Accounts (Development)
When running in `Development` after `dotnet ef database update`, `SeedData` creates:
- **Administrator:** `admin`
- **Pharmacist:** `pharmacist`
- **Cashier:** `cashier`
(Default password is read from `Seed:DefaultPassword` in `appsettings.Development.json`.)
