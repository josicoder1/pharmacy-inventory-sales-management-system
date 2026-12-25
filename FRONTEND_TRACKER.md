# PharmaCare Frontend Implementation Tracker

Figma Design: [PharmaCare Design File (`Hx7ztlaj1cisI5ig2i3VQT`)](https://www.figma.com/design/Hx7ztlaj1cisI5ig2i3VQT)  
Tech Stack: **React + TypeScript + Vite** (served on `http://localhost:5173`, matching backend CORS) calling **PharmaCare.API** (`http://localhost:5000/api`)

Legend: `[ ]` Not started / In progress | `[x]` Implemented & verified end-to-end against live API + Figma

> **Workflow rule:** Only tick `[x]` after testing the screen in the browser (desktop `1440×900` + assigned tablet/mobile views) against its Figma node, SRS Acceptance Criteria (`US-01`–`US-32`), Business Rules (`BR-01`–`BR-17`), and role checks (`401` redirect / `403` Denied view).

---

## Phase 0 — Shared Frontend Foundation & Design System (Owner: Yoseph Tadesse | Branch: `feat/fe-m1-shell-auth-settings-audit`)
- [x] Vite + React + TypeScript project scaffolded in `frontend/` (with `.env.example` setting `VITE_API_BASE_URL=http://localhost:5000`)
- [x] Exact Figma design tokens configured from `01 · Design System` (`2:246`):
  - [x] Colors (`--color-navy #16213e`, `--color-primary #2563eb`, `--color-background #f5f8fd`, `--color-surface #ffffff`, `--color-border #c9d3e6`, semantic success/warning/error/gold/neutral containers)
  - [x] Typography (`Inter` + `Spline Sans Mono` for ETB amounts, batch numbers, receipt numbers, and counts)
  - [x] Spacing (`4 / 8 / 16 / 24 / 32px`), Radii (`4 / 8 / 12 / 9999px`), Card shadow (`0 1px 3px #14213d0f`)
- [x] Reusable UI primitives from `01 · Design System`:
  - [x] `Button` (`Primary`, `Secondary`, `Danger`, `Ghost`, `Tint` × `Md`/`Sm`)
  - [x] `Badge` (`Success`, `Warning`, `Danger`, `Info`, `Gold`, `Neutral`)
  - [x] `InputField` (`Default`, `Focused`, `Error`, `Disabled`, plus `SelectField` & `TextAreaField`)
  - [x] `NavItem` (`Active`, `Default`) + `17–18px` Lucide icons & `BrandLogo` SVG
  - [x] `StatCard` (`2:229`), `AlertBanner` (`Info`, `Warning`, `Danger`, `Success`), `Modal`, `ConfirmDialog`, `DataTable`, `Toast`, `EmptyState`
- [x] Shared API client (`src/api/client.ts`) attaching `Authorization: Bearer <accessToken>` and intercepting `401` to clear session and redirect to `/login?reason=expired` (plus `downloadAuthenticatedFile` Blob helper)
- [x] `AuthContext` + `ProtectedRoute` + role-based sidebar AppShell (`ADMINISTRATOR MENU`, `PHARMACIST MENU`, `CASHIER MENU`, responsive mobile/tablet drawer, footer with `Password` & `Logout`)
- [x] Route map registered so Modules 2–5 plug in cleanly without editing shared files

---

## Module 1 — Auth, Shell, Users, Settings & Audit (Owner: Yoseph Tadesse | Branch: `feat/fe-m1-shell-auth-settings-audit`)
**Figma Frames (10):** `4:36`, `4:67`, `4:85`, `4:103`, `4:120`, `5:1797`, `5:2020`, `15:1823`, `15:2824`, `6:2194`
- [x] **US-01** Login page — Default (`4:36`), Invalid credentials (`4:67`), Inactive account (`4:85`), 30-min session expired (`4:103`), Mobile (`6:2194`) wired to `POST /api/auth/login` + `GET /api/auth/me` + `POST /api/auth/logout`
- [x] **US-20** Change Password screen — shared modal/page (`4:120`, `15:1823`, `15:2824`) wired to `POST /api/auth/change-password` (>= 8 chars, confirm match, != current)
- [x] **US-02** 403 Access Denied view (`4:120`) for unauthorized role routes
- [x] **US-02** Admin Users Management (`5:1797`) wired to `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status`, `GET /api/users/roles` (self-deactivation guard surfaced)
- [x] **US-30** System Settings (`5:1797`) wired to `GET/PUT /api/settings` (`VATRate`, `NearExpiryDays`, `MaxCashierDiscount`, `ReceiptHeader`)
- [x] **US-29** Read-only Audit Log (`5:2020`) wired to `GET /api/audit-logs` with filters (`userId`, `actionType`, `tableName`, `fromDate`, `toDate`) + pagination

---

## Module 2 — Master Data & Medicine Search (Owner: Oliad Dandena Lamesa | Branch: `feat/fe-m2-master-data-search`)
**Figma Frames (5):** `4:466`, `52:2400`, `4:691`, `5:2420`, `6:1855`
- [ ] **US-03** Categories management (`4:466`) wired to `GET/POST/PUT/DELETE /api/categories` (unique name error, `409` delete blocked message when in use)
- [ ] **US-05** Suppliers directory (`4:466`, `52:2400`) wired to `GET/POST/PUT/DELETE /api/suppliers` and `PATCH /api/suppliers/{id}/status` (required phone, soft deactivate `BR-14`)
- [ ] **US-04** Medicines Catalog Admin (`4:691`) wired to `GET/POST/PUT /api/medicines` and `PATCH /api/medicines/{id}/status` (unique Name+Strength+Form `BR-01`, Rx flag, price change confirmation note for `PRICE_CHANGE` audit, soft deactivate)
- [ ] **US-07** Pharmacist Medicines & Batches view (`5:2420`) calling `GET /api/medicines?search=...` and `GET /api/medicines/{id}/availability` showing full batch breakdown (Batch #, Expiry, Remaining Qty)
- [ ] **US-07** Cashier Medicine Search (`6:1855`) calling `GET /api/medicines?search=...` and `GET /api/medicines/{id}/availability` showing **Total Available Qty only** (NO batch numbers, expiry dates, or cost prices)

---

## Module 3 — Purchasing & Stock Receiving (Owner: Pawlos Diriba | Branch: `feat/fe-m3-purchasing-receiving`)
**Figma Frames (5):** `4:940`, `15:1974`, `4:1174`, `5:2590`, `5:2743`
- [ ] **US-21** Purchase Orders list & Draft CRUD — Admin (`4:940`), Pharmacist (`5:2590`), New Draft PO (`15:1974`) wired to `GET/POST/PUT/DELETE /api/purchase-orders`, multi-status filter, printable PO view, edit/delete disabled after `Draft` (`BR-16`)
- [ ] **US-21** `"Auto-Fill Low-Stock Items"` button wired to `GET /api/purchase-orders/suggested-reorder`
- [ ] **US-22** Admin-only PO Approve & Cancel actions (`4:940`) wired to `POST /api/purchase-orders/{id}/approve` and `POST /api/purchase-orders/{id}/cancel` (mandatory reason modal; hidden/disabled for Pharmacist)
- [ ] **US-06, US-23** Receive Stock Delivery — Admin (`4:1174`) & Pharmacist (`5:2743`) wired to `GET /api/purchase-orders/receivable` and `GET/POST /api/stock-receipts` (direct delivery vs PO-linked mode, expiry > today validation `BR-04`, unique batch #, cost price > 0, partial/full receipt status update)

---

## Module 4 — Sales POS, FEFO, Cancellations & Returns (Owner: Borifan Dabasa Erkisa | Branch: `feat/fe-m4-sales-pos-returns`)
**Figma Frames (12):** `5:903`, `5:1132`, `5:1349`, `15:2141`, `15:2333`, `15:2955`, `6:1590`, `6:1751`, `6:1970`, `15:3129`, `6:2226`, `6:2300`
- [ ] **US-11, US-25, US-27** New Sale POS — Admin (`5:903`), Pharmacist (`15:2141`), Cashier (`6:1590`), Tablet (`6:2300`), Mobile (`6:2226`) wired to `GET /api/medicines?search=...`, `GET /api/settings`, `POST /api/sales` (live subtotal / discount / VAT-on-discounted-subtotal / grand total preview `BR-10`, payment method `Cash` + change / `Mobile money` / `Bank transfer` + ref, mandatory `PrescriptionReferenceNumber` for `Rx Only` `BR-13`)
- [ ] **US-24** Discount Validation & Pharmacist/Admin Approval Modal (`6:1751`) triggered when Cashier discount `> MaxCashierDiscount` (mandatory reason + `approverUsername` + `approverPassword` sent to server `BR-09`)
- [ ] **US-12** Customer Receipt & Reprint — Admin (`5:1132`), Pharmacist (`15:2955`), Cashier (`15:3129`) wired to `GET /api/sales/{saleId}/receipt?reprint=true` with printable stylesheet (`window.print()`)
- [ ] **US-14** Sales History — Admin/Pharmacist (`5:1349`, `15:2333`, filtered) & Cashier (`6:1970`, own sales only) wired to `GET /api/sales` and `GET /api/sales/{saleId}`
- [ ] **US-13** Same-day Sale Cancellation modal (`5:1349`, `15:2333`, Admin/Pharmacist only) wired to `POST /api/sales/{saleId}/cancel` (reason required, `BR-11`)
- [ ] **US-26** 7-day Customer Returns drawer/modal (`5:1349`, `15:2333`, Admin/Pharmacist only) wired to `GET /api/sales/by-receipt/{receiptNumber}/returnable` and `POST /api/returns` (mandatory `isUnopenedConfirmed` checkbox, restock vs write-off summary `BR-17`)

---

## Module 5 — Stock Control, Alerts, Movements, Dashboard & Reports (Owner: Sinishaw Bezabih | Branch: `feat/fe-m5-stock-alerts-reports`)
**Figma Frames (14):** `4:221`, `4:1398`, `4:1626`, `5:695`, `5:1576`, `5:2241`, `5:2893`, `5:3045`, `15:2494`, `15:2662`, `6:2082`, `6:2212`, `6:2246`, `6:2262`
- [ ] **US-19** Administrator Dashboard (`4:221`) & Tablet view (`6:2262`) wired to `GET /api/dashboard/summary` (4 KPI cards, alerts preview, recent sales, 7-day revenue bar chart, pending PO approvals card)
- [ ] **US-09, US-10** Pharmacist Home Workspace (`5:2241`), Alerts screens (`4:1626`, `5:2893`), Mobile Alerts (`6:2212`) wired to `GET /api/alerts/low-stock` and `GET /api/alerts/expiry` with PDF/XLSX download (`?export=pdf|xlsx`)
- [ ] **US-07, US-08, US-18** Stock & Batches / Write-Off / Movement History — Admin (`4:1398`) & Pharmacist (`15:2494`) wired to `GET /api/medicines/{id}/availability`, `GET/POST /api/stock-adjustments` (`Damage`/`Expiry`/`Loss`/`Correction` + required reason), and `GET /api/medicines/{id}/movements` (date filter, SRS labels)
- [ ] **US-28** Physical Stocktake — Admin (`5:695`), Pharmacist (`5:2893`, `15:2662`) wired to `GET/POST /api/stocktakes`, `GET /api/stocktakes/{id}`, `PUT /api/stocktakes/{id}/counts`, `POST /api/stocktakes/{id}/post` (live variance, lock after `Posted`)
- [ ] **US-15, US-16, US-17, US-32** Reports Suite — Admin (`5:1576`) & Pharmacist Daily Sales (`5:3045`) wired to `GET /api/reports/daily-sales`, `monthly-sales`, `stock-value` (category filter), `purchases` (date range) with PDF/XLSX Blob downloads
- [ ] **US-31** Cashier My Shift Summary — Desktop (`6:2082`) & Mobile (`6:2246`) wired to `GET /api/reports/my-shift-summary?date=...` + printable view

---

## Final Frontend Integration & Quality Gate (All 5 Members)
- [ ] All 46 Figma app/responsive frames verified visually against `02 · App Screens & Prototype`
- [ ] Complete RBAC navigation & route protection verified for `Administrator`, `Pharmacist`, and `Cashier`
- [ ] Every mutation shows proper loading, success toast, and API error messages (inline field validation + banner for `400`/`403`/`409`/`500`)
- [ ] PDF/Excel exports download cleanly using authenticated fetch + `Blob` (not raw `<a href>` which drops the Bearer token)
- [ ] `npm run build` succeeds with zero TypeScript errors across all merged branches
- [ ] `README.md` updated with frontend setup & run instructions (`npm install && npm run dev`)
