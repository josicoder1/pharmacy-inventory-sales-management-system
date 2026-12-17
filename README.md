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
3. **Create the initial EF Core migration (Phase 0 Lead, once) and apply to SQL Server:**
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```
4. **Run the API & open Swagger:**
   ```bash
   dotnet run
   ```
   Browse to `https://localhost:<port>/swagger` (or check `GET /api/health`).

## Seeded Demo Accounts (Development)
When running in `Development` after `dotnet ef database update`, `SeedData` creates:
- **Administrator:** `admin`
- **Pharmacist:** `pharmacist`
- **Cashier:** `cashier`
(Default password is read from `Seed:DefaultPassword` in `appsettings.Development.json`.)
