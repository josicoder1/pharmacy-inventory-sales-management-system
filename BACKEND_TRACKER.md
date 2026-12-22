# PharmaCare Backend Implementation Tracker

Legend: `[ ]` Not started / In progress | `[x]` Implemented & verified in Swagger

> **Workflow rule:** Only tick `[x]` after testing the endpoint in Swagger against its SRS Acceptance Criteria (`US-01`–`US-32`), Business Rules (`BR-01`–`BR-17`), and role checks (`401` / `403`).

---

## Phase 0 — Shared Foundation & 24-Table Schema (Owner: Yoseph Tadesse)
- [x] Solution `PharmaCare.sln` & `PharmaCare.API` layered folders created (`Controllers`, `Services`, `Interfaces`, `Data`, `Entities`, `DTOs`, `Middleware`, `Helpers`, `Seed`)
- [x] All 24 EF Core entities & `PharmacyDbContext` configured
  - [x] Security & Config: `UserRoles`, `Users`, `SystemSettings`, `AuditLogs`
  - [x] Master Data: `MedicineCategories`, `Medicines`, `Suppliers`
  - [x] Purchasing & Receiving: `PurchaseOrders`, `PurchaseOrderDetails`, `StockReceipts`, `StockReceiptDetails`, `MedicineBatches`
  - [x] Sales & Returns: `Sales`, `SaleDetails`, `SaleBatchAllocations`, `SalePayments`, `SaleCancellations`, `CustomerReturns`, `CustomerReturnDetails`
  - [x] Stock Control: `Stocktakes`, `StocktakeDetails`, `StockAdjustments`, `StockAdjustmentDetails`, `StockMovements`
- [x] All Deliverable 2 constraints configured (`UQ_Medicines_NameStrengthForm`, `UQ_ReceiptDetail_Medicine`, `FK_Batch_ReceiptLine`, `UQ_Batch_MedicineBatchNo`, `CK_PO_Approved`, `CK_PO_Cancelled`, `CK_Sales_DiscountApproval`, `CK_Sales_Totals`, `CK_RetDet_Split`, `CK_Stocktake_Posted`, `CK_Adj_Stocktake`, `CK_Mov_Source`, `SettingId = 1`)
- [x] Computed persisted column `StocktakeDetails.Variance` & all 9 recommended indexes (Deliverable 2 Section 6.4) configured
- [x] Shared interfaces & services implemented (`ICurrentUserService`, `IAuditService`, `ISettingsService`, `IStockMovementService`)
- [x] Password hashing helper (`PasswordHasher`), JWT token + 30-min inactivity session middleware, Global Exception Middleware, CORS & Swagger configured
- [x] Idempotent `SeedData` (`Administrator`, `Pharmacist`, `Cashier`, `SystemSettings` row `1`, demo accounts)
- [x] Initial EF Core migration generated (`20261218181114_InitialCreate` checked in; apply locally with `dotnet ef database update`)

---

## Module 1 — Auth, Users, Settings & Audit (Owner: Yoseph Tadesse | Branch: `feat/m1-auth-settings-audit`)
- [x] **US-01** `POST /api/auth/login` + `GET /api/auth/me` + `POST /api/auth/logout` + hashed password check + distinct `"Account is inactive"` block + **30-min inactivity timeout**
- [x] **US-02** User CRUD (`GET/POST/PUT/PATCH status /api/users`, `GET /api/users/roles`, unique username, >= 8 char password, self-deactivation guard, 403 non-Admin)
- [x] **US-20** `POST /api/auth/change-password` (all roles, >= 8 chars, != current)
- [x] **US-29** `GET /api/audit-logs` (filter by user/action/table/date, paginated, append-only, 403 non-Admin)
- [x] **US-30** `GET/PUT /api/settings` (`VATRate` 0–100, `NearExpiryDays` 1–365, `MaxCashierDiscount` 0–100, `ReceiptHeader`, cache invalidation, audit log)

## Module 2 — Master Data & Search (Owner: Oliad Dandena Lamesa | Branch: `feat/m2-master-data-search`)
- [ ] **US-03** Categories CRUD (`/api/categories`, unique name `BR-01`, delete blocked when in use)
- [ ] **US-04** Medicines CRUD (`/api/medicines`, unique Name+Strength+Form `BR-01`, `PRICE_CHANGE` audit, soft deactivate `BR-14`)
- [ ] **US-05** Suppliers CRUD (`/api/suppliers`, unique name `BR-01`, required phone, soft deactivate `BR-14`)
- [ ] **US-07** Medicine search (`GET /api/medicines?search=...`) + role-filtered availability (`/api/medicines/{id}/availability`: batches for Admin/Pharmacist, total only for Cashier)

## Module 3 — Purchasing & Stock Receiving (Owner: Pawlos Diriba | Branch: `feat/m3-purchasing-receiving`)
- [x] **US-21** Draft PO CRUD (`/api/purchase-orders`, `suggested-reorder`, unique `OrderNumber`, edit/delete blocked after Draft `BR-16`)
- [x] **US-22** Admin-only PO Approve & Cancel (`/approve`, `/cancel` with reason, 403 for Pharmacist/Cashier)
- [x] **US-06** Direct stock delivery (`/api/stock-receipts`, reject `ExpiryDate <= Today` `BR-04`, unique batch per medicine, `CostPrice > 0`, `StockMovements` `Receipt`)
- [x] **US-23** PO-linked receiving (Approved/Partially received only, supplier/medicine match, partial/full status transition)

## Module 4 — Sales POS, FEFO, Cancellations & Returns (Owner: Borifan Dabasa Erkisa | Branch: `feat/m4-sales-pos-returns`)
- [x] **US-11** Atomic multi-item sale (`POST /api/sales`, **FEFO** earliest-expiry deduction `BR-05`, VAT on discounted total `BR-10`)
- [x] **US-24** Discount limit check (`MaxCashierDiscount`) + server-verified Pharmacist/Admin override & reason (`BR-09`)
- [x] **US-25** Payment recording (`Cash` + change, `Mobile money` / `Bank transfer` + reference)
- [x] **US-27** Prescription-only enforcement (`PrescriptionReferenceNumber` required when `IsPrescriptionOnly = 1`, `BR-13`)
- [x] **US-12** Receipt endpoint (`GET /api/sales/{id}/receipt` + `reprint` flag)
- [x] **US-14** Sales history (`GET /api/sales`, Cashier own only, Admin/Pharmacist filtered)
- [x] **US-13** Same-day cancellation (`POST /api/sales/{id}/cancel`, `BR-11`, restore batches, `StockMovements` `Cancellation`, `AuditLogs`, 403 Cashier)
- [x] **US-26** 7-day customer returns (`POST /api/returns`, `IsUnopenedConfirmed = 1`, unexpired restock vs expired write-off `BR-17`, `AuditLogs`, 403 Cashier)

## Module 5 — Stock Control, Alerts, Movements & Reports (Owner: Sinishaw Bezabih | Branch: `feat/m5-stock-alerts-reports`)
- [x] **US-08** Stock adjustment / write-off (`POST /api/stock-adjustments`, mandatory reason, `RemainingQuantity >= 0`, `StockMovements`, `AuditLogs`)
- [x] **US-28** Stocktake (`POST /api/stocktakes`, save counts, variance, `POST /post` immutable + adjustments)
- [x] **US-18** Medicine movement history (`GET /api/medicines/{id}/movements`, date filter, SRS movement labels)
- [x] **US-09** Low-stock alerts (`GET /api/alerts/low-stock`, `<= ReorderLevel`, printable reorder list)
- [x] **US-10** Expiry alerts (`GET /api/alerts/expiry`, `Expired` & `Near expiry` within `NearExpiryDays`, PDF/Excel export)
- [x] **US-15** Daily sales report (Admin & Pharmacist, net of cancellations/returns `BR-12`, payment totals, PDF/Excel export)
- [x] **US-16** Monthly sales report by medicine (Admin only, sorted DESC by revenue, PDF/Excel export)
- [x] **US-17** Stock & stock-value report (Admin only, `RemainingQuantity * CostPrice`, category filter, PDF/Excel export)
- [x] **US-19** Admin dashboard summary (`GET /api/dashboard/summary`, KPIs + 7-day trend + pending PO count + recent sales)
- [x] **US-31** Cashier shift summary (`GET /api/reports/my-shift-summary`, own sales & returns against own sales, printable)
- [x] **US-32** Purchase report by supplier & period (Admin only, ordered vs received qty & cost, PDF/Excel export)

---

## Final Integration & Quality Gate (All 5 Members)
- [ ] All 17 Business Rules (`BR-01`–`BR-17`) verified end-to-end
- [ ] Server-side RBAC verified (`401` unauthenticated, `403` unauthorized role on every endpoint)
- [ ] Performance verified on seed dataset (searches < 3s, sale save < 2s)
- [ ] `README.md` verified with clean setup & run instructions
