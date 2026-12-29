# PharmaCare Frontend Collaboration Prompts & Onboarding Guide

This guide gives every team member their exact branch, owned folders, Figma node IDs, live backend API endpoints, and a self-contained AI prompt aligned with:
- **Figma Design:** [PharmaCare Design File (`Hx7ztlaj1cisI5ig2i3VQT`)](https://www.figma.com/design/Hx7ztlaj1cisI5ig2i3VQT)
  - Page `00 · Cover & Story Traceability` (`0:1`)
  - Page `01 · Design System` (`2:2`, board `2:246`)
  - Page `02 · App Screens & Prototype` (`2:3`, Sections 1–5 = 46 app & responsive screens; Sections 6–7 = interactive editor/preview overlays)
- **Live Backend API:** `backend/PharmaCare.API` (`http://localhost:5000`, Swagger at `http://localhost:5000/swagger`)
- **Postman Suite:** `postman/PharmaCare.postman_collection.json`
- **Tracking Checklist:** `FRONTEND_TRACKER.md`

---

## Shared Design System Tokens (From Figma `2:246`)
Every module MUST use these exact tokens defined once in Phase 0 (`frontend/src/styles/tokens.css` or Tailwind `@theme`):
- **Colors:**
  - Navy Sidebar: `#16213e` (`--color-navy`), hover `#252f4d` (`--color-navy-hover`), muted text `#a0aace` (`--color-navy-muted`), text `#ffffff` (`--color-on-navy`)
  - Primary Action: `#2563eb` (`--color-primary`), container `#dbe1ff` (`--color-primary-container`), on-container `#00174b` (`--color-on-primary-container`)
  - Background / Surface: `#f5f8fd` (`--color-background`), `#ffffff` (`--color-surface`), `#f0f4fa` (`--color-surface-subtle`)
  - Borders: `#c9d3e6` (`--color-border`), `#a7aabb` (`--color-border-strong`)
  - Text: `#16213e` (`--color-on-surface`), `#434655` (`--color-on-surface-subtle`), `#5a5e6d` (`--color-on-surface-muted`)
  - Status Containers:
    - Success: bg `#dcfce7`, text `#14532d`
    - Warning: bg `#fef3c7`, text `#78350f`, accent `#b45309`
    - Danger/Error: bg `#fee2e2`, text `#7f1d1d`, accent `#b91c1c`
    - Gold (`Rx Only` / highlight): bg `#ffefcd`, text `#3d2f00`, accent `#f2c94c`
    - Neutral: bg `#e2e8f0`, text `#334155`
- **Typography:**
  - UI Font: `Inter` (`Display / Hero` 28/36 700, `Headline / Page` 22/28 700, `Headline / Section` 18/26 600, `Title / Card` 15/22 600, `Body / Medium` 13/20 500, `Body / Regular` 13/20 400, `Body / Small` 12/18 400, `Label / Form` 12/16 600)
  - Mono Font: `Spline Sans Mono` (`12/18 500`) for **all ETB currency amounts, batch numbers, receipt numbers, PO numbers, and stock quantities**
- **Spacing / Radius / Shadow:**
  - Spacing: `4px` (`xs`), `8px` (`sm`), `16px` (`md`), `24px` (`lg`), `32px` (`xl`)
  - Radii: `4px` (`sm`), `8px` (`md`), `12px` (`lg`), `9999px` (`full`)
  - Card Shadow: `0 1px 3px rgba(20, 33, 61, 0.06)` (`#14213D0F`)

---

## Team Onboarding Steps (Do This First)
1. Ensure you are on latest `main` (there is no `develop` branch — all backend PRs merged into `main`):
   ```bash
   git checkout main
   git pull origin main
   ```
2. Create your assigned frontend feature branch (after Phase 0 is merged into `main`):
   - **Yoseph Tadesse:** `feat/fe-m1-shell-auth-settings-audit`
   - **Oliad Dandena Lamesa:** `feat/fe-m2-master-data-search`
   - **Pawlos Diriba:** `feat/fe-m3-purchasing-receiving`
   - **Borifan Dabasa Erkisa:** `feat/fe-m4-sales-pos-returns`
   - **Sinishaw Bezabih:** `feat/fe-m5-stock-alerts-reports`
3. Start the backend API on `http://localhost:5000` (CORS already allows `http://localhost:5173` and `http://localhost:3000`):
   ```bash
   cd backend/PharmaCare.API
   ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5000 dotnet run
   ```
4. In a second terminal, start the React frontend:
   ```bash
   cd frontend
   npm install
   npm run dev
   ```
5. Seeded demo accounts (password: `PharmaCare@123`): `admin` (`Administrator`), `pharmacist` (`Pharmacist`), `cashier` (`Cashier`).
6. **File-ownership rule:** Do NOT edit `frontend/src/styles/tokens.css`, `frontend/src/components/ui/`, `frontend/src/api/client.ts`, `frontend/src/context/AuthContext.tsx`, `frontend/src/App.tsx`, or another teammate's feature folder (`frontend/src/features/<module>/`) without coordinating with Yoseph.
7. Copy your prompt below into your AI coding assistant, test every screen against the live backend and Figma design, tick `[x]` in `FRONTEND_TRACKER.md`, and open a Pull Request into `main`.

---

## Prompt 1 — Yoseph Tadesse (Phase 0 Foundation + Module 1: Auth, Shell, Users, Settings & Audit)
> Branch: `feat/fe-m1-shell-auth-settings-audit` | Stories: `US-01`, `US-02`, `US-20`, `US-29`, `US-30`  
> Figma Nodes: `2:246` (Design System), `4:36`, `4:67`, `4:85`, `4:103`, `4:120`, `5:1797`, `5:2020`, `15:1823`, `15:2824`, `6:2194`  
> Owned Folders: `frontend/` root config, `src/styles/`, `src/components/ui/`, `src/components/layout/`, `src/api/client.ts`, `src/context/AuthContext.tsx`, `src/features/auth/`, `src/features/admin/`

```text
You are building Phase 0 (Frontend Foundation & Design System) and Module 1 (Authentication, App Shell, Users, System Settings & Audit Log) for PharmaCare in `frontend/` using React + TypeScript + Vite on branch `feat/fe-m1-shell-auth-settings-audit` branched from `main`.
Reference the Figma file `Hx7ztlaj1cisI5ig2i3VQT` (`01 · Design System` board `2:246`, Section 1 Auth, Section 2 Admin frames `5:1797` & `5:2020`, Change Password `15:1823`/`15:2824`, Mobile Login `6:2194`).

1. Project Setup & Design Tokens:
   - Scaffold Vite + React + TypeScript in `frontend/` with `react-router-dom`, `axios` (or typed fetch wrapper), `lucide-react`, and Google Fonts (`Inter` and `Spline Sans Mono`).
   - Add `.env.example` with `VITE_API_BASE_URL=http://localhost:5000`.
   - Define exact CSS custom properties from Figma `2:246` (`--color-navy: #16213e`, `--color-primary: #2563eb`, `--color-background: #f5f8fd`, `--color-surface: #ffffff`, `--color-border: #c9d3e6`, success/warning/error/gold/neutral containers, radii, shadows, spacing).
   - Build reusable components in `src/components/ui/`: `Button` (Primary/Secondary/Danger/Ghost × Md/Sm), `Badge` (Success/Warning/Danger/Info/Gold/Neutral), `InputField` (Default/Focused/Error/Disabled), `StatCard`, `AlertBanner` (Info/Warning/Danger/Success), `Modal`, `DataTable`, `Toast`, `EmptyState`, and `ConfirmDialog`.

2. Shared API Client & Auth Context:
   - `src/api/client.ts`: base URL from `import.meta.env.VITE_API_BASE_URL`, attaches `Authorization: Bearer <accessToken>` on every request, includes a helper `downloadAuthenticatedFile(url, fallbackFilename)` using `response.blob()` for PDF/XLSX exports, and handles `401` by clearing auth state and redirecting to `/login?reason=expired` (only when a session was active).
   - `src/context/AuthContext.tsx`: stores `{ accessToken, expiresAtUtc, userId, username, fullName, role }` (NOTE: backend LoginResponse uses `accessToken` and `role`, NOT `token` or `roleName`). Hydrates session with `GET /api/auth/me` on reload.
   - `ProtectedRoute` accepts `allowedRoles` and renders the Figma `403 Access Denied` screen (`4:120`) when an authenticated user lacks permission.

3. Role-Specific AppShell Layout (`src/components/layout/AppShell.tsx`):
   - Left fixed dark navy sidebar (`#16213e`, collapsible drawer on tablet `834px` and mobile `390px`), brand header (`PharmaCare` + pharmacy name from `/api/settings` `receiptHeader`), role menu section label:
     * `ADMINISTRATOR MENU`: Dashboard, New Sale (POS), Sales History, Medicines, Categories, Suppliers, Purchase Orders, Receive Stock, Stock & Batches, Alerts, Stocktake, Reports, Users & Settings, Audit Log.
     * `PHARMACIST MENU`: Home/Alerts, New Sale (POS), Sales History & Returns, Medicines & Batches, Purchase Orders, Receive Stock, Stock & Batches, Stocktake, Daily Sales Report.
     * `CASHIER MENU`: New Sale (POS), Medicine Search, My Sales History, My Shift Summary.
   - Bottom sidebar footer: current user's `fullName`, `role`, `Password` button (Secondary, opens Change Password page/modal), and `Logout` button (Danger red, calls `POST /api/auth/logout`).
   - Top header bar: page title, formatted current date + `ETB`, and role pill badge.
   - Register placeholder route entries for Modules 2–5 so teammates only fill their own `src/features/<module>/` folders.

4. Module 1 Screens (exact live API contracts):
   - Login (`4:36`, `4:67`, `4:85`, `4:103`, Mobile `6:2194`): `POST /api/auth/login` with `{ username, password }`. Show distinct AlertBanners for `"Invalid username or password"`, `"Account is inactive"`, and 30-min session expiration (`?reason=expired`). Redirect by role: Admin -> `/dashboard`, Pharmacist -> `/pharmacist`, Cashier -> `/pos`.
   - Change Password (`4:120`, `15:1823`, `15:2824`, US-20): `POST /api/auth/change-password` with `{ currentPassword, newPassword }`. Enforce >= 8 chars, confirm password match, and != current password.
   - Users & System Settings (`5:1797`, Admin only):
     * Users tab (US-02): `GET /api/users` (`roleId`, `isActive`, `search`), `GET /api/users/roles`, `POST /api/users`, `PUT /api/users/{id}`, `PATCH /api/users/{id}/status` (`{ isActive }`). Prevent/surface error when admin tries to deactivate self.
     * Settings tab (US-30): `GET /api/settings`, `PUT /api/settings` (`{ vatRate, nearExpiryDays, maxCashierDiscount, receiptHeader }`). Validate ranges (0–100, 1–365, 0–100).
   - Audit Log (`5:2020`, Admin only, US-29): strictly read-only table calling `GET /api/audit-logs?userId=&actionType=&tableName=&fromDate=&toDate=&page=&pageSize=25`, showing expandable JSON diff for `oldValue`/`newValue` and pagination controls.

5. Verify all states in browser, run `npm run build`, and tick `[x]` for Phase 0 & Module 1 in `FRONTEND_TRACKER.md`.
```

---

## Prompt 2 — Oliad Dandena Lamesa (Module 2: Master Data & Medicine Search)
> Branch: `feat/fe-m2-master-data-search` | Stories: `US-03`, `US-04`, `US-05`, `US-07`  
> Figma Nodes: `4:466`, `52:2400`, `4:691`, `5:2420`, `6:1855`  
> Owned Folder: `frontend/src/features/master-data/`

```text
You are implementing Module 2 (Categories, Suppliers, Medicines Catalog & Role-Aware Medicine Search) for PharmaCare in `frontend/src/features/master-data/` on branch `feat/fe-m2-master-data-search` branched from `main`.
Reuse Phase 0 shared components (`src/components/ui/`), `src/api/client.ts`, `AuthContext`, and CSS design tokens. Do NOT modify shared layout/UI files or other teammates' feature folders.
Reference Figma file `Hx7ztlaj1cisI5ig2i3VQT`: `4:466`, `52:2400`, `4:691`, `5:2420`, `6:1855`.

Implement strictly against the live backend API (`http://localhost:5000/swagger`):
1. Categories Management (`4:466` — US-03):
   - Route: `/categories` (Admin edits; Pharmacist/Cashier read-only if accessed).
   - API: `GET /api/categories?activeOnly=`, `POST /api/categories`, `PUT /api/categories/{categoryId}`, `DELETE /api/categories/{categoryId}`.
   - Payload: `{ categoryName, description, isActive }`.
   - Handle `409 Conflict` for duplicate name (`BR-01`) and when deleting a category in use by medicines (display clear AlertBanner advising deactivation instead).

2. Suppliers Directory (`4:466`, `52:2400` — US-05):
   - Route: `/suppliers`.
   - API: `GET /api/suppliers?activeOnly=`, `POST /api/suppliers`, `PUT /api/suppliers/{supplierId}`, `PATCH /api/suppliers/{supplierId}/status` (`{ isActive }`), `DELETE /api/suppliers/{supplierId}`.
   - Payload: `{ supplierName, phoneNumber, email, address, isActive }`. Phone number required.
   - Support soft deactivate/reactivate toggle (`BR-14`) and surface `409` if deleting a supplier linked to POs or receipts.

3. Medicines Catalog (`4:691` Admin, `5:2420` Pharmacist — US-04):
   - Route: `/medicines`.
   - API:
     * `GET /api/medicines?search={term}` (NOTE: search endpoint is query param on `/api/medicines`, NOT `/api/medicines/search`)
     * `GET /api/medicines/{medicineId}`
     * `POST /api/medicines` & `PUT /api/medicines/{medicineId}` (payload: `{ categoryId, medicineName, genericName, strength, dosageForm, unit, sellingPrice, reorderLevel, isPrescriptionOnly }`) — allowed for `Administrator` & `Pharmacist`.
     * `PATCH /api/medicines/{medicineId}/status` (`{ isActive }`) for soft deactivate/reactivate (there is no hard DELETE endpoint).
   - Use `Spline Sans Mono` for `sellingPrice` (ETB) and `reorderLevel`. Display Gold `Badge` for `Rx Only`, Neutral for `OTC`.
   - Show an inline notice when editing `sellingPrice` explaining that the change is logged in Audit Logs (`PRICE_CHANGE`) without altering historical receipts (`BR-06`).
   - Show `409` inline error when duplicate `(medicineName, strength, dosageForm)` violates `BR-01`.

4. Role-Aware Medicine Availability Drawer / Search (`5:2420` Pharmacist/Admin, `6:1855` Cashier — US-07):
   - Route: `/medicine-search` (Cashier) + slide-over/modal on `/medicines` (Admin/Pharmacist).
   - Calls `GET /api/medicines/{medicineId}/availability` -> returns `{ medicineId, availableQuantity, batches }`.
   - For `Administrator` & `Pharmacist`: display `availableQuantity` AND the `batches` table (`batchNumber`, `expiryDate`, `remainingQuantity` in monospace).
   - For `Cashier` (`6:1855`): display ONLY `availableQuantity` and status pill (`In Stock` / `Out of Stock` / `Rx Only` / `OTC`). Never render batch numbers, expiry dates, or cost columns even if present.

5. Verify CRUD, search, RBAC, and `409` error states against live backend, run `npm run build`, and tick `[x]` for Module 2 in `FRONTEND_TRACKER.md`.
```

---

## Prompt 3 — Pawlos Diriba (Module 3: Purchasing & Stock Receiving)
> Branch: `feat/fe-m3-purchasing-receiving` | Stories: `US-06`, `US-21`, `US-22`, `US-23`  
> Figma Nodes: `4:940`, `15:1974`, `4:1174`, `5:2590`, `5:2743`  
> Owned Folder: `frontend/src/features/purchasing/`

```text
You are implementing Module 3 (Purchase Orders, Admin Approval & Stock Receiving) for PharmaCare in `frontend/src/features/purchasing/` on branch `feat/fe-m3-purchasing-receiving` branched from `main`.
Reuse Phase 0 shared components (`src/components/ui/`), `src/api/client.ts`, `AuthContext`, and CSS design tokens. Do NOT modify shared layout/UI files or other teammates' feature folders.
Reference Figma file `Hx7ztlaj1cisI5ig2i3VQT`: `4:940`, `15:1974`, `4:1174`, `5:2590`, `5:2743`.

Implement strictly against the live backend API (`http://localhost:5000/swagger`) — accessible to `Administrator` and `Pharmacist` only (`Cashier` gets 403):
1. Purchase Orders List & Detail (`4:940` Admin, `5:2590` Pharmacist — US-21, US-22):
   - Route: `/purchase-orders`.
   - API: `GET /api/purchase-orders?status=&supplierId=&fromDate=&toDate=` (supports comma-separated multi-status filter e.g. `Approved,Partially received`), `GET /api/purchase-orders/{id}`, `DELETE /api/purchase-orders/{id}`.
   - Color-coded status badges: `Draft` (Neutral/Info), `Approved` (Primary/Info), `Partially received` (Warning), `Received` (Success), `Cancelled` (Danger).
   - Edit & Delete buttons are ONLY enabled when `status === "Draft"` (`BR-16`).
   - Printable PO view using `window.print()` with `pharmacyHeader`, supplier contact info, ordered/received/outstanding quantities, and estimated total in `Spline Sans Mono`.
   - **Admin-only controls (`role === "Administrator"`):**
     * `Approve` button (`POST /api/purchase-orders/{id}/approve`) for `Draft` POs.
     * `Cancel` button + modal requiring `cancellationReason` (`POST /api/purchase-orders/{id}/cancel`) for `Draft` or `Approved` POs.

2. Create / Edit Draft Purchase Order (`15:1974` — US-21):
   - Route: `/purchase-orders/new` and `/purchase-orders/:id/edit`.
   - API: `GET /api/suppliers?activeOnly=true`, `GET /api/medicines`, `GET /api/purchase-orders/suggested-reorder`, `POST /api/purchase-orders`, `PUT /api/purchase-orders/{id}`.
   - Payload: `{ supplierId, lines: [{ medicineId, quantityOrdered, unitCost }] }`.
   - Include the **"Auto-Fill Low-Stock Items"** button that calls `GET /api/purchase-orders/suggested-reorder` and populates `lines` using each item's `suggestedQuantity` and `lastUnitCost`.
   - Prevent duplicate medicines in the same PO client-side, enforce `quantityOrdered >= 1` and `unitCost > 0`, and display live `Estimated Total` in `ETB`.

3. Receive Stock Delivery (`4:1174` Admin, `5:2743` Pharmacist — US-06, US-23):
   - Route: `/receive-stock`.
   - Toggle between two modes:
     * **Direct Delivery (No PO)** (`US-06`): pick active supplier and add medicine batch lines (`medicineId`, `batchNumber`, `expiryDate`, `quantityReceived`, `costPrice`).
     * **Receive Against Purchase Order** (`US-23`): load dropdown from `GET /api/purchase-orders/receivable`, auto-lock `supplierId` to the PO supplier, populate PO lines showing `QuantityOrdered`, `QuantityReceivedSoFar`, `OutstandingQuantity`, and pass `purchaseOrderId` + `purchaseOrderDetailId` on each line.
   - API: `POST /api/stock-receipts` (plus Delivery History tab using `GET /api/stock-receipts` and `GET /api/stock-receipts/{id}`).
   - Strict client & server validation feedback:
     * `expiryDate` must be strictly in the future (`> today`, `BR-04` — show `"Expired medicine cannot be received"`).
     * `costPrice > 0`, `quantityReceived >= 1`, unique `batchNumber` per medicine (show `409` message clearly).
     * Prevent receiving more than `outstandingQuantity` when PO-linked.

4. Verify full Draft -> Approve -> Partial Receive -> Full Receive -> Direct Delivery flow against live backend, run `npm run build`, and tick `[x]` for Module 3 in `FRONTEND_TRACKER.md`.
```

---

## Prompt 4 — Borifan Dabasa Erkisa (Module 4: Sales POS, FEFO, Cancellations & Returns)
> Branch: `feat/fe-m4-sales-pos-returns` | Stories: `US-11`, `US-12`, `US-13`, `US-14`, `US-24`, `US-25`, `US-26`, `US-27`  
> Figma Nodes: `5:903`, `5:1132`, `5:1349`, `15:2141`, `15:2333`, `15:2955`, `6:1590`, `6:1751`, `6:1970`, `15:3129`, `6:2226`, `6:2300`  
> Owned Folder: `frontend/src/features/sales/`

```text
You are implementing Module 4 (POS Sales, Discount Approval, Receipts, Sales History, Cancellations & 7-Day Returns) for PharmaCare in `frontend/src/features/sales/` on branch `feat/fe-m4-sales-pos-returns` branched from `main`.
Reuse Phase 0 shared components (`src/components/ui/`), `src/api/client.ts`, `AuthContext`, and CSS design tokens. Do NOT modify shared layout/UI files or other teammates' feature folders.
Reference Figma file `Hx7ztlaj1cisI5ig2i3VQT`: `5:903`, `5:1132`, `5:1349`, `15:2141`, `15:2333`, `15:2955`, `6:1590`, `6:1751`, `6:1970`, `15:3129`, `6:2226`, `6:2300`.

Implement strictly against the live backend API (`http://localhost:5000/swagger`):
1. New Sale POS (`5:903` Admin, `15:2141` Pharmacist, `6:1590` Cashier, Tablet `6:2300`, Mobile `6:2226` — US-11, US-24, US-25, US-27):
   - Route: `/pos`.
   - Load `GET /api/settings` on mount for `vatRate` and `maxCashierDiscount`.
   - Search active medicines with `GET /api/medicines?search={term}` (debounced), and check available stock with `GET /api/medicines/{id}/availability` (never show batch/cost data to Cashier).
   - Responsive two-column layout on desktop/tablet (search catalog left, cart/checkout right), stacked tabs/drawer on mobile (`390px`).
   - Tag badges in catalog: `Out of Stock` (Danger, disabled Add), `Rx Only` (Gold), `OTC` (Neutral).
   - Prescription check (`US-27`, `BR-13`): if any cart line has `isPrescriptionOnly`, display a required `Prescription Reference #` input and block checkout until filled.
   - Live totals in `Spline Sans Mono` (`BR-10`): `Subtotal`, `DiscountAmount = Subtotal * discountPercent / 100`, `DiscountedSubtotal`, `VATAmount = DiscountedSubtotal * vatRate / 100`, `GrandTotal`.
   - Discount Approval Modal (`6:1751` — US-24, `BR-09`):
     * If `role === "Cashier"` and `discountPercent > maxCashierDiscount`, open the approval modal requiring `discountReason`, `approverUsername`, and `approverPassword` (Pharmacist/Admin credentials verified server-side).
     * If `role` is `Administrator` or `Pharmacist` and `discountPercent > maxCashierDiscount`, require only `discountReason`.
   - Payment section (`US-25`): exact strings `"Cash"`, `"Mobile money"`, or `"Bank transfer"`. Show computed `Change` for `Cash` (`amountReceived >= grandTotal`); require `paymentReference` for `Mobile money` / `Bank transfer`.
   - Submit `POST /api/sales` and navigate to `/sales/:saleId/receipt`.

2. Customer Receipt & Reprint (`5:1132` Admin, `15:2955` Pharmacist, `15:3129` Cashier — US-12):
   - Route: `/sales/:saleId/receipt` (supports `?reprint=true`).
   - API: `GET /api/sales/{saleId}/receipt?reprint={bool}`.
   - Display `receiptHeader`, `receiptNumber` (`Spline Sans Mono`), `saleDate`, `cashierName`, line items, discount, VAT, grand total, payment method/ref, change, and a clear `"REPRINT"` badge when `isReprint === true`. Provide `window.print()` button with clean `@media print` CSS hiding sidebar/buttons.

3. Sales History (`5:1349` Admin, `15:2333` Pharmacist, `6:1970` Cashier — US-14):
   - Route: `/sales`.
   - API: `GET /api/sales?fromDate=&toDate=&cashierUserId=&status=&receiptNumber=` and `GET /api/sales/{saleId}` detail drawer showing batch allocations (for Admin/Pharmacist), payment, cancellation, and return records.
   - Cashiers see only their own sales (hide Cashier filter dropdown and Cancel/Return buttons).

4. Same-Day Cancellation (`5:1349`, `15:2333` — Admin & Pharmacist ONLY — US-13, BR-11):
   - Button opens confirmation modal requiring `cancellationReason`. Calls `POST /api/sales/{saleId}/cancel`. Surface `409` cleanly for non-same-day, already cancelled, or sales with returns.

5. 7-Day Customer Returns (`5:1349`, `15:2333` — Admin & Pharmacist ONLY — US-26, BR-17):
   - Drawer/modal allowing lookup by receipt number via `GET /api/sales/by-receipt/{receiptNumber}/returnable`.
   - Show eligibility badge (7-day window & `Completed` status).
   - For each line: input `quantityReturned` (0..`returnableQty`), required `isUnopenedConfirmed` checkbox, and required `returnReason`.
   - Submit `POST /api/returns` and display refund total plus split (`restockedQuantity` vs `writeOffQuantity` for expired batches).

6. Verify Cash sale, Discount Override + Rx + Mobile money sale, Receipt Reprint, Return, and Cancellation against live backend, run `npm run build`, and tick `[x]` for Module 4 in `FRONTEND_TRACKER.md`.
```

---

## Prompt 5 — Sinishaw Bezabih (Module 5: Stock Control, Alerts, Movements, Dashboard & Reports)
> Branch: `feat/fe-m5-stock-alerts-reports` | Stories: `US-08`, `US-09`, `US-10`, `US-15`, `US-16`, `US-17`, `US-18`, `US-19`, `US-28`, `US-31`, `US-32`  
> Figma Nodes: `4:221`, `4:1398`, `4:1626`, `5:695`, `5:1576`, `5:2241`, `5:2893`, `5:3045`, `15:2494`, `15:2662`, `6:2082`, `6:2212`, `6:2246`, `6:2262`  
> Owned Folder: `frontend/src/features/inventory-reports/`

```text
You are implementing Module 5 (Admin Dashboard, Pharmacist Workspace, Stock Adjustments, Physical Stocktake, Movement History, Alerts, Reports Suite & Cashier Shift Summary) for PharmaCare in `frontend/src/features/inventory-reports/` on branch `feat/fe-m5-stock-alerts-reports` branched from `main`.
Reuse Phase 0 shared components (`src/components/ui/`), `src/api/client.ts` (including `downloadAuthenticatedFile` for PDF/XLSX exports), `AuthContext`, and CSS design tokens. Do NOT modify shared layout/UI files or other teammates' feature folders.
Reference Figma file `Hx7ztlaj1cisI5ig2i3VQT`: `4:221`, `4:1398`, `4:1626`, `5:695`, `5:1576`, `5:2241`, `5:2893`, `5:3045`, `15:2494`, `15:2662`, `6:2082`, `6:2212`, `6:2246`, `6:2262`.

Implement strictly against the live backend API (`http://localhost:5000/swagger`):
1. Administrator Dashboard (`4:221`, Tablet `6:2262` — US-19, Admin only):
   - Route: `/dashboard`.
   - API: `GET /api/dashboard/summary` -> `{ todaySales, todayInvoiceCount, lowStockCount, expiredBatchesCount, nearExpiryBatchesCount, todayReceiptsCount, pendingApprovalPurchaseOrders, awaitingReceiptPurchaseOrders, last7Days, alertPreview, recentSales }`.
   - Match the Figma 4-column `StatCard` row (`Today's Sales` in ETB, `Low-Stock Medicines`, `Near-Expiry Batches`, `Active/Expired`), 2-column middle row (`Inventory & Expiry Alerts` table with `View All Alerts`, `Recent Counter Sales` table with `+ New Sale (POS)`), and bottom row (`7-Day Sales Revenue Trend` bar chart with `recharts` or pure SVG/CSS bars highlighting today in `#2563eb`, plus `Admin Governance & Approvals` card with deep links to POs, Settings, and Audit Log).

2. Pharmacist Home Workspace & Alerts (`5:2241`, `4:1626`, `5:2893`, Mobile `6:2212` — US-09, US-10):
   - Routes: `/pharmacist` and `/alerts`.
   - API: `GET /api/alerts/low-stock` (`?export=pdf|xlsx`) and `GET /api/alerts/expiry` (`?export=pdf|xlsx`).
   - Show tabs/cards for **Low-Stock Reorder List** (with `SuggestedOrderQuantity`) and **Expiry Alerts** (`Expired` Danger badge vs `Near expiry` Warning badge + `DaysToExpiry`).
   - Export buttons must call `downloadAuthenticatedFile(...)` using Bearer token (never raw `<a href>`).

3. Stock & Batches / Adjustments / Movement History (`4:1398` Admin, `15:2494` Pharmacist — US-07, US-08, US-18):
   - Route: `/stock`.
   - Select a medicine (`GET /api/medicines?search=...`) -> load batches (`GET /api/medicines/{id}/availability`) and movement history (`GET /api/medicines/{id}/movements?fromDate=&toDate=`).
   - Stock Adjustment / Write-Off modal (`US-08`): `POST /api/stock-adjustments` with `{ adjustmentType, reason, details: [{ batchId, quantityChange }] }` where `adjustmentType` is `"Damage"`, `"Expiry"`, `"Loss"`, or `"Correction"`. Show `GET /api/stock-adjustments` history tab.
   - Display SRS movement labels returned by the API (`Received`, `Sold`, `Adjusted`, `Cancelled`, `Returned`) with signed `QuantityChange` in `Spline Sans Mono`.

4. Physical Stocktake (`5:695` Admin, `5:2893` & `15:2662` Pharmacist — US-28):
   - Route: `/stocktake`.
   - API: `GET /api/stocktakes`, `POST /api/stocktakes` (Create Draft), `GET /api/stocktakes/{id}`, `PUT /api/stocktakes/{id}/counts` (`{ lines: [{ stocktakeDetailId, countedQuantity }] }`), `POST /api/stocktakes/{id}/post`.
   - Show live `Variance = countedQuantity - systemQuantity` in `Spline Sans Mono`. Once `status === "Posted"`, make all inputs read-only and hide Save/Post buttons. Block/warn Post if any line is still uncounted.

5. Reports Suite (`5:1576` Admin, `5:3045` Pharmacist — US-15, US-16, US-17, US-32):
   - Route: `/reports` (Pharmacist sees **Daily Sales** tab only; Admin sees all 4 tabs).
   - Tabs:
     * **Daily Sales** (`US-15`, Admin & Pharmacist): `GET /api/reports/daily-sales?date=&export=pdf|xlsx` (KPI totals, payment method breakdown, medicines sold table, empty message).
     * **Monthly Sales by Medicine** (`US-16`, Admin only): `GET /api/reports/monthly-sales?year=&month=&export=pdf|xlsx` (bar/table sorted by revenue DESC + daily trend).
     * **Stock Value** (`US-17`, Admin only): `GET /api/reports/stock-value?categoryId=&export=pdf|xlsx` (category filter dropdown from `GET /api/categories`).
     * **Purchases by Supplier** (`US-32`, Admin only): `GET /api/reports/purchases?fromDate=&toDate=&export=pdf|xlsx` (expandable supplier groups -> PO rows).
   - Every tab includes `Export PDF` and `Export Excel` buttons using `downloadAuthenticatedFile(...)`.

6. Cashier Shift Summary (`6:2082` Desktop, `6:2246` Mobile — US-31, Cashier ONLY):
   - Route: `/my-shift-summary`.
   - API: `GET /api/reports/my-shift-summary?date=`.
   - Display invoice count, total sales, refunds, net sales, payment method breakdown in `Spline Sans Mono`, and `window.print()` button.

7. Verify all dashboards, alerts, exports (PDF/XLSX open correctly), adjustments, stocktake post, and shift summary against live backend, run `npm run build`, and tick `[x]` for Module 5 in `FRONTEND_TRACKER.md`.
```
