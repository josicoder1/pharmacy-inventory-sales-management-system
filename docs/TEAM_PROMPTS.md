# PharmaCare Backend Collaboration Prompts & Onboarding Guide

This guide gives every team member their exact branch, owned files, and a self-contained AI prompt aligned with:
- `SRS_Pharmacy_Inventory_and_Sales_Management_System_v3.pdf` (SRS v3.0)
- `Deliverable_2_Logical_Schema_Data_Dictionary.pdf` (24-table Schema v2.0)
- Figma Deliverable 3 (`PharmaCare Pharmacy Management System - Deliverable 3`)

## Team Onboarding Steps (Do This First)
1. Clone the repository and switch to `develop`:
   ```bash
   git clone <REPO_URL>
   cd pharmacy-inventory-sales-management-system
   git checkout develop
   git pull origin develop
   ```
2. Create your assigned feature branch:
   - **Yoseph Tadesse:** `feat/m1-auth-settings-audit`
   - **Oliad Dandena Lamesa:** `feat/m2-master-data-search`
   - **Pawlos Diriba:** `feat/m3-purchasing-receiving`
   - **Borifan Dabasa Erkisa:** `feat/m4-sales-pos-returns`
   - **Sinishaw Bezabih:** `feat/m5-stock-alerts-reports`
3. Configure your local SQL Server connection string in `backend/PharmaCare.API/appsettings.Development.json` (git-ignored) or via `dotnet user-secrets`, then create and apply the migration (once Phase 0 is merged):
   ```bash
   cd backend/PharmaCare.API
   dotnet ef database update
   dotnet run
   ```
4. **Do NOT modify** `Entities/`, `Data/PharmacyDbContext.cs`, `Migrations/`, or another teammate's `Controllers/` or `Services/`.
5. Copy your prompt below into your AI coding assistant, test every endpoint in Swagger (`/swagger`), tick `[x]` in `BACKEND_TRACKER.md`, and open a Pull Request into `develop`.

---

## Prompt 1 — Yoseph Tadesse (Module 1: Auth, Users, Settings & Audit)
> Branch: `feat/m1-auth-settings-audit` | Stories: `US-01`, `US-02`, `US-20`, `US-29`, `US-30`

```text
You are implementing Module 1 (Authentication, Users, System Settings & Audit Log) for PharmaCare on ASP.NET Core Web API (.NET 8) in `backend/PharmaCare.API` on branch `feat/m1-auth-settings-audit` branched from `develop`.
Phase 0 (all 24 Entities, PharmacyDbContext, constraints, SeedData, ICurrentUserService, IAuditService, ISettingsService, IStockMovementService, PasswordHasher, JwtService, and SessionTimeoutMiddleware) is already scaffolded. Do NOT break existing Phase 0 contracts.

Implement strictly per SRS v3.0, Deliverable 2, and Figma Deliverable 3:
1. Auth & 30-Min Inactivity Session Timeout (US-01, US-20):
   - Create `Controllers/AuthController.cs`, `Services/AuthService.cs`, and `DTOs/Auth/`.
   - `POST /api/auth/login`: verify username + `PasswordHasher.Verify(...)`. If wrong credentials return 401 `"Invalid username or password"`; if `IsActive == false` return 401 `"Account is inactive"`. Generate JWT with unique `jti`, register active session in `ISessionTracker` (sliding 30-minute window), log `LOGIN` via `IAuditService`, and return `{ token, expiresAt, userId, username, fullName, roleName }`.
   - `POST /api/auth/logout` (`[Authorize]`): remove `jti` from `ISessionTracker`.
   - `POST /api/auth/change-password` (`[Authorize]`, US-20): verify current password, enforce new password >= 8 chars and != current password, update `PasswordHash`.
   - `GET /api/auth/me` (`[Authorize]`): return current logged-in user profile & role.
2. Users Management (US-02 — `[Authorize(Roles = "Administrator")]`, 403 for Pharmacist/Cashier):
   - Create `Controllers/UsersController.cs`, `Services/UserService.cs`, and `DTOs/Users/`.
   - `GET /api/users`, `GET /api/users/{id}`, `POST /api/users`, `PUT /api/users/{id}`, `PATCH /api/users/{id}/status` (activate/deactivate without deleting history, BR-14).
   - Enforce unique `Username` (`"Username already exists"`), valid `RoleId`, and password >= 8 chars before hashing.
3. System Settings (US-30 — `[Authorize(Roles = "Administrator")]` for PUT; `[Authorize]` for GET):
   - Create `Controllers/SettingsController.cs` and `DTOs/Settings/`.
   - `GET /api/settings`, `PUT /api/settings`: validate `VATRate` (0..100), `NearExpiryDays` (1..365), `MaxCashierDiscount` (0..100), `ReceiptHeader`. Update `UpdatedBy` and `UpdatedAt` on `SystemSettings` row `SettingId = 1` and invalidate settings cache if used.
4. Audit Log (US-29 — `[Authorize(Roles = "Administrator")]`, 403 for others):
   - Create `Controllers/AuditLogsController.cs` and `DTOs/AuditLogs/`.
   - `GET /api/audit-logs`: filter by `userId`, `actionType`, `fromDate`, `toDate`, paginated, newest first. Provide NO create/update/delete endpoints (strictly read-only).
5. Create initial migration (`dotnet ef migrations add InitialCreate`) if not yet created, apply to SQL Server, verify in Swagger (including 401 on expired/missing token & 403 on unauthorized role), and tick `[x]` in `BACKEND_TRACKER.md`.
```

---

## Prompt 2 — Oliad Dandena Lamesa (Module 2: Master Data & Medicine Search)
> Branch: `feat/m2-master-data-search` | Stories: `US-03`, `US-04`, `US-05`, `US-07`

```text
You are implementing Module 2 (Master Data & Medicine Search) for PharmaCare on ASP.NET Core Web API (.NET 8) in `backend/PharmaCare.API` on branch `feat/m2-master-data-search` branched from `develop`.
Do NOT edit Entities/, Data/PharmacyDbContext.cs, Migrations/, or other members' files. Reuse `PharmacyDbContext`, `IAuditService`, and `ICurrentUserService`.

Implement strictly per SRS v3.0, Deliverable 2, and Figma Deliverable 3:
1. Medicine Categories (US-03 — Administrator ONLY for POST/PUT/DELETE/PATCH; `[Authorize]` for GET):
   - Create `Controllers/CategoriesController.cs`, `Services/CategoryService.cs`, and `DTOs/Categories/`.
   - `GET /api/categories` (include `medicineCount` and optional `isActive` filter), `POST /api/categories`, `PUT /api/categories/{id}`, `PATCH /api/categories/{id}/status`, `DELETE /api/categories/{id}`.
   - Enforce unique `CategoryName` (BR-01).
   - On `DELETE`: if any medicine references `CategoryId`, refuse with 409 `"Category is in use by medicines and cannot be deleted; mark it inactive instead."`
2. Suppliers (US-05 — Administrator ONLY for POST/PUT/DELETE/PATCH; Administrator & Pharmacist for GET):
   - Create `Controllers/SuppliersController.cs`, `Services/SupplierService.cs`, and `DTOs/Suppliers/`.
   - `GET /api/suppliers` (search by name/phone, filter `isActive`), `POST /api/suppliers`, `PUT /api/suppliers/{id}`, `PATCH /api/suppliers/{id}/status`, `DELETE /api/suppliers/{id}`.
   - Enforce unique `SupplierName` (BR-01) and non-empty `PhoneNumber`.
   - On `DELETE`: if linked to `PurchaseOrders` or `StockReceipts`, refuse with 409 and offer deactivation (BR-14).
3. Medicines Catalog (US-04 — Administrator ONLY for POST/PUT/DELETE/PATCH; `[Authorize]` for GET):
   - Create `Controllers/MedicinesController.cs`, `Services/MedicineService.cs`, and `DTOs/Medicines/`.
   - `GET /api/medicines` (paginated, filterable by `categoryId`, `isActive`, `isPrescriptionOnly`, `search`), `POST /api/medicines`, `PUT /api/medicines/{id}`, `PATCH /api/medicines/{id}/status`, `DELETE /api/medicines/{id}`.
   - Validate required fields: `MedicineName`, `GenericName`, `CategoryId` (must exist & be active), `Strength`, `DosageForm`, `Unit`, `SellingPrice > 0` (BR-02), `ReorderLevel >= 0` (BR-02), `IsPrescriptionOnly`.
   - Enforce unique `(MedicineName, Strength, DosageForm)` (BR-01) with clear field-level validation error.
   - On `PUT`: if `SellingPrice` changes, log `PRICE_CHANGE` via `IAuditService` with old & new price; historical `SaleDetails.UnitPrice` remains untouched (BR-06).
   - On `DELETE`: if medicine has `PurchaseOrderDetails`, `StockReceiptDetails`, `MedicineBatches`, or `SaleDetails`, refuse delete with 409 offering `IsActive = false` (BR-14).
4. Medicine Search & Role-Aware Availability (US-07 — Administrator, Pharmacist, Cashier):
   - `GET /api/medicines/search?query=...`: search active medicines matching `MedicineName` or `GenericName`. Return `MedicineId`, `MedicineName`, `GenericName`, `Strength`, `DosageForm`, `Unit`, `SellingPrice`, `IsPrescriptionOnly`, `TotalAvailableQuantity` (sum of `MedicineBatches.RemainingQuantity` where `ExpiryDate > Today`, BR-03 & BR-04), `IsOutOfStock` (`TotalAvailableQuantity == 0`), and `Tag` (`"Out of Stock"` if 0, else `"Rx Only"` if `IsPrescriptionOnly`, else `"OTC"`, matching Figma POS table).
   - `GET /api/medicines/{id}/availability`:
     * For `Administrator` or `Pharmacist`: return medicine summary + `TotalAvailableQuantity` + `Batches` list (`BatchId`, `BatchNumber`, `ExpiryDate`, `RemainingQuantity`, `CostPrice`, expiry status).
     * For `Cashier`: return medicine summary + `TotalAvailableQuantity` ONLY (`Batches = null` so batch & cost details are hidden per US-07 AC-3 and Figma Section 4).
5. Use `.AsNoTracking()` and SQL-level projections (< 3s for 10,000 medicines).
6. Update `BACKEND_TRACKER.md` ticking `[x]` for US-03, US-04, US-05, US-07 after Swagger verification.
```

---

## Prompt 3 — Pawlos Diriba (Module 3: Purchasing & Stock Receiving)
> Branch: `feat/m3-purchasing-receiving` | Stories: `US-06`, `US-21`, `US-22`, `US-23`

```text
You are implementing Module 3 (Purchasing & Stock Receiving) for PharmaCare on ASP.NET Core Web API (.NET 8) in `backend/PharmaCare.API` on branch `feat/m3-purchasing-receiving` branched from `develop`.
Do NOT edit Entities/, Data/PharmacyDbContext.cs, Migrations/, or other members' files. Reuse `PharmacyDbContext`, `ICurrentUserService`, and `IStockMovementService`.

Implement strictly per SRS v3.0, Deliverable 2, and Figma Deliverable 3:
1. Purchase Orders — Draft CRUD & Printable PO (US-21 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/PurchaseOrdersController.cs`, `Services/PurchaseOrderService.cs`, and `DTOs/PurchaseOrders/`.
   - `GET /api/purchase-orders` (filter by `status`, `supplierId`, `fromDate`, `toDate`), `GET /api/purchase-orders/{id}` (header, supplier info, lines with `QuantityOrdered`, `QuantityReceivedSoFar`, `OutstandingQuantity`, and printable PO fields).
   - `GET /api/purchase-orders/suggested-reorder`: returns active medicines where non-expired `AvailableQuantity <= ReorderLevel`, with `SuggestedQuantity = Math.Max(1, (ReorderLevel * 2) - AvailableQuantity)` for the Figma `"Auto-Fill Low-Stock Items"` button.
   - `POST /api/purchase-orders`: require active `SupplierId` and >= 1 line with active `MedicineId`, `QuantityOrdered >= 1` (BR-02), optional `UnitCost > 0`. Generate unique `OrderNumber` (e.g., `PO-2026-0001`), set `Status = "Draft"`, `CreatedBy = currentUser.UserId`, `OrderDate = UtcNow`.
   - `PUT /api/purchase-orders/{id}` and `DELETE /api/purchase-orders/{id}`: ONLY allowed when `Status == "Draft"` (BR-16). Reject any non-Draft edit/delete with 409.
2. Purchase Orders — Approval & Cancellation (US-22 — `[Authorize(Roles = "Administrator")]`; 403 for Pharmacist & Cashier):
   - `POST /api/purchase-orders/{id}/approve`: require `Status == "Draft"`. Set `Status = "Approved"`, `ApprovedBy = currentUser.UserId`, `ApprovedDate = UtcNow`.
   - `POST /api/purchase-orders/{id}/cancel`: require non-empty `CancellationReason`. Reject if PO is `Partially received` or `Received` (or has `StockReceipts`). Set `Status = "Cancelled"`, `CancelledBy = currentUser.UserId`, `CancelledDate = UtcNow`.
3. Stock Receiving — Direct Delivery & Against Approved PO (US-06, US-23 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/StockReceiptsController.cs`, `Services/StockReceiptService.cs`, and `DTOs/StockReceipts/`.
   - `POST /api/stock-receipts`: run inside a **single SQL transaction** (`BeginTransactionAsync`):
     * Generate unique `ReceiptNumber`, record `SupplierId`, optional `PurchaseOrderId`, optional `SupplierInvoiceNumber`, `ReceivedBy = currentUser.UserId`, `ReceiptDate = UtcNow`, `Notes`.
     * If `PurchaseOrderId` is provided (US-23):
       - Verify PO `Status` is `"Approved"` or `"Partially received"` (BR-16).
       - Verify `SupplierId == PO.SupplierId`.
       - Verify each line has `PurchaseOrderDetailId` belonging to that PO with matching `MedicineId`.
       - Compute `previouslyReceived` from existing `StockReceiptDetails`; if `QuantityReceived > (QuantityOrdered - previouslyReceived)`, reject with `"Receiving quantity exceeds outstanding order"`.
     * For every line (US-06 & US-23):
       - Validate `QuantityReceived >= 1` and `CostPrice > 0` (BR-02).
       - Validate `ExpiryDate > Today` (strictly future date; if today or past, reject with `"Expired medicine cannot be received"`, BR-04).
       - Validate `(MedicineId, BatchNumber)` is unique in `MedicineBatches`; reject duplicates with field error.
       - Insert `StockReceiptDetails` -> insert `MedicineBatches` (`RemainingQuantity = QuantityReceived`) -> call `IStockMovementService.RecordAsync(..., movementType: "Receipt", quantityChange: +QuantityReceived, stockReceiptDetailId: detail.StockReceiptDetailId)`.
     * If linked to a PO, recalculate all PO lines: if every line has `totalReceived == QuantityOrdered`, set `PO.Status = "Received"`, else `"Partially received"`.
   - `GET /api/stock-receipts` and `GET /api/stock-receipts/{id}` for delivery history.
4. Update `BACKEND_TRACKER.md` ticking `[x]` for US-06, US-21, US-22, US-23 after Swagger verification.
```

---

## Prompt 4 — Borifan Dabasa Erkisa (Module 4: Sales POS, FEFO, Cancellations & Returns)
> Branch: `feat/m4-sales-pos-returns` | Stories: `US-11`, `US-12`, `US-13`, `US-14`, `US-24`, `US-25`, `US-26`, `US-27`

```text
You are implementing Module 4 (Sales POS, FEFO Allocation, Payments, Cancellations & Customer Returns) for PharmaCare on ASP.NET Core Web API (.NET 8) in `backend/PharmaCare.API` on branch `feat/m4-sales-pos-returns` branched from `develop`.
Do NOT edit Entities/, Data/PharmacyDbContext.cs, Migrations/, or other members' files. Reuse `PharmacyDbContext`, `ICurrentUserService`, `ISettingsService`, `IAuditService`, and `IStockMovementService`.

Implement strictly per SRS v3.0, Deliverable 2, and Figma Deliverable 3:
1. Record Multi-Item Sale (US-11, US-24, US-25, US-27 — `[Authorize(Roles = "Administrator,Pharmacist,Cashier")]`):
   - Create `Controllers/SalesController.cs`, `Services/SaleService.cs`, and `DTOs/Sales/`.
   - `POST /api/sales`: execute inside a **single atomic transaction** (`IsolationLevel.Serializable` or row-level lock on `MedicineBatches` so concurrent cashiers cannot oversell):
     * Reject empty items or any `Quantity <= 0` (BR-02).
     * Load `SystemSettings` (`VATRate`, `MaxCashierDiscount`, `ReceiptHeader`).
     * Discount validation (US-24): reject `DiscountPercent < 0 || DiscountPercent > 100`. If `currentUser.RoleName == "Cashier"` and `DiscountPercent > settings.MaxCashierDiscount`:
       - Require non-empty `DiscountReason` and server-side verification of an active `Pharmacist` or `Administrator` approver (`ApproverUsername` + `ApproverPassword` verified using `PasswordHasher.Verify`). Store `DiscountApprovedBy` & `DiscountReason`. Reject if missing/invalid.
     * For each item:
       - Verify medicine exists and `IsActive == true`.
       - Prescription check (US-27, BR-13): if `medicine.IsPrescriptionOnly == true`, resolve `PrescriptionReferenceNumber` from item OR cart-level `PrescriptionReferenceNumber`; if still empty, reject (`"Prescription reference number is required"`).
       - Query available non-expired batches (`MedicineId == item.MedicineId && ExpiryDate > Today && RemainingQuantity > 0`) ordered by **`ExpiryDate ASC, BatchId ASC` (FEFO, BR-04, BR-05)**.
       - If sum of `RemainingQuantity < item.Quantity`, roll back and return 400 showing available quantity.
       - Create `SaleDetails` (snapshot `UnitPrice = medicine.SellingPrice`, `LineTotal = item.Quantity * medicine.SellingPrice`, BR-06).
       - Allocate across earliest-expiring batches: decrement `MedicineBatches.RemainingQuantity`, insert `SaleBatchAllocations`, and call `IStockMovementService.RecordAsync(..., movementType: "Sale", quantityChange: -allocatedQty, saleBatchAllocationId: alloc.AllocationId)`.
     * Totals (rounded to 2 decimals so `CK_Sales_Totals` ALWAYS passes):
       - `Subtotal = SUM(LineTotal)`
       - `DiscountAmount = Math.Round(Subtotal * DiscountPercent / 100m, 2, MidpointRounding.AwayFromZero)`
       - `DiscountedTotal = Subtotal - DiscountAmount`
       - `VATAmount = Math.Round(DiscountedTotal * settings.VATRate / 100m, 2, MidpointRounding.AwayFromZero)` (BR-10)
       - `GrandTotal = DiscountedTotal + VATAmount`
     * Payment (US-25): `PaymentMethod` must be `"Cash"`, `"Mobile money"`, or `"Bank transfer"`. Validate `AmountReceived >= GrandTotal` (for Mobile money/Bank transfer, require non-empty `PaymentReference`). Compute `ChangeAmount = AmountReceived - GrandTotal`. Create `SalePayments` (1:1).
     * Generate unique `ReceiptNumber` (e.g., `RCP-2026-0001`) and return full Receipt DTO (`ReceiptHeader`, `ReceiptNumber`, `SaleDate`, cashier name, lines, discount, VAT, grand total, payment method, reference, change, `IsReprint = false`).
2. Receipts & Sales History (US-12, US-14):
   - `GET /api/sales/{id}/receipt?reprint=true`: returns printable receipt DTO with `IsReprint` flag. Cashiers can only access their own sales (403 otherwise).
   - `GET /api/sales`: if `Cashier`, strictly filter `UserId == currentUser.UserId`; if `Pharmacist` or `Administrator`, support filters `fromDate`, `toDate`, `cashierUserId`, `status`, `receiptNumber`.
   - `GET /api/sales/{id}`: full sale details, prescription refs, payment, cancellation, and return records.
3. Same-Day Sale Cancellation (US-13 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - `POST /api/sales/{id}/cancel`: require non-empty `CancellationReason`. Reject if already `Cancelled` or has `CustomerReturns`. Enforce **same-day rule** (`SaleDate.Date == Today`, BR-11).
   - In a DB transaction: set `Sale.Status = "Cancelled"`, insert `SaleCancellations`, restore `QuantityAllocated` to each original batch in `SaleBatchAllocations`, write one `StockMovements` (`MovementType = "Cancellation"`, `SaleCancellationId`, `QuantityChange = +QuantityAllocated`) per restored batch, and log `CANCEL` via `IAuditService`.
4. Customer Returns within 7 Days (US-26 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/ReturnsController.cs`, `Services/ReturnService.cs`, and `DTOs/Returns/`.
   - `GET /api/sales/by-receipt/{receiptNumber}/returnable`: returns original sale lines with `SoldQty`, `AlreadyReturnedQty`, and `ReturnableQty`, plus eligibility (`<= 7 days` and `Status == "Completed"`).
   - `POST /api/returns`:
     * Verify `Sale.Status == "Completed"` and `Today <= SaleDate.Date.AddDays(7)` (BR-11).
     * Require non-empty `ReturnReason` and `IsUnopenedConfirmed == true` on every line (BR-17).
     * Verify `QuantityReturned >= 1` and cumulative returned qty `<= SaleDetails.Quantity`.
     * Allocate across original `SaleBatchAllocations` (tracking prior returns per batch):
       - `UnitPrice = SaleDetails.UnitPrice`, `RefundAmount = QuantityReturned * UnitPrice` (BR-06, US-26).
       - If original batch `ExpiryDate > Today`: `RestockedQuantity = qty`, `WriteOffQuantity = 0`, increment `MedicineBatches.RemainingQuantity`, and write `StockMovements` (`MovementType = "Return"`, `CustomerReturnDetailId`, `QuantityChange = +qty`).
       - If original batch `ExpiryDate <= Today`: `RestockedQuantity = 0`, `WriteOffQuantity = qty`, do NOT restock batch and do NOT write `StockMovements` (BR-17), still include `RefundAmount` in `TotalRefund`.
     * Generate unique `ReturnNumber`, save `CustomerReturns` (`TotalRefund = sum of line refunds`), and log `RETURN` via `IAuditService`.
5. Update `BACKEND_TRACKER.md` ticking `[x]` for US-11, US-12, US-13, US-14, US-24, US-25, US-26, US-27 after Swagger verification.
```

---

## Prompt 5 — Sinishaw Bezabih (Module 5: Stock Control, Alerts, Movements & Reports)
> Branch: `feat/m5-stock-alerts-reports` | Stories: `US-08`, `US-09`, `US-10`, `US-15`, `US-16`, `US-17`, `US-18`, `US-19`, `US-28`, `US-31`, `US-32`

```text
You are implementing Module 5 (Stock Adjustments, Stocktake, Movement History, Alerts, Reports & Dashboard) for PharmaCare on ASP.NET Core Web API (.NET 8) in `backend/PharmaCare.API` on branch `feat/m5-stock-alerts-reports` branched from `develop`.
Do NOT edit Entities/, Data/PharmacyDbContext.cs, Migrations/, or other members' files. Reuse `PharmacyDbContext`, `ICurrentUserService`, `ISettingsService`, `IAuditService`, and `IStockMovementService`.
Install `ClosedXML` (Excel .xlsx) and `QuestPDF` (PDF) in `PharmaCare.API` for exports if not already installed.

Implement strictly per SRS v3.0, Deliverable 2, and Figma Deliverable 3:
1. Stock Adjustments / Write-Offs (US-08 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/StockAdjustmentsController.cs`, `Services/StockAdjustmentService.cs`, and `DTOs/StockControl/`.
   - `POST /api/stock-adjustments`: in a DB transaction, accept `AdjustmentType` (`Damage`, `Expiry`, `Loss`, `Correction`), non-empty `Reason`, and lines (`BatchId`, `QuantityChange != 0`).
   - If `QuantityChange < 0`, ensure `Batch.RemainingQuantity + QuantityChange >= 0` (BR-03).
   - Update `MedicineBatches.RemainingQuantity`, save `StockAdjustments` + `StockAdjustmentDetails`, record `StockMovements` (`WriteOff` when negative write-off for Damage/Expiry/Loss; `Adjustment` otherwise), and log `STOCK_ADJUST` via `IAuditService`.
   - `GET /api/stock-adjustments` for history.
2. Physical Stocktake (US-28 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/StocktakesController.cs` and `Services/StocktakeService.cs`.
   - `POST /api/stocktakes`: create `Draft` stocktake and populate `StocktakeDetails` for all batches (`SystemQuantity = batch.RemainingQuantity`, `CountedQuantity = null`).
   - `GET /api/stocktakes`, `GET /api/stocktakes/{id}` (returns batches, `SystemQuantity`, `CountedQuantity`, computed `Variance`).
   - `PUT /api/stocktakes/{id}/counts`: allowed ONLY while `Status == "Draft"`; save `CountedQuantity >= 0`.
   - `POST /api/stocktakes/{id}/post`: allowed ONLY while `Status == "Draft"` and EVERY line has `CountedQuantity != null`. In a DB transaction: for lines with `Variance != 0`, create `StockAdjustments` (`AdjustmentType = "Stocktake"`, `StocktakeId = id`, `Reason = "Stocktake"`), `StockAdjustmentDetails` (`QuantityChange = Variance`), update `MedicineBatches.RemainingQuantity = CountedQuantity`, write `StockMovements` (`Adjustment`), set `Status = "Posted"` & `PostedAt = UtcNow`. Reject any edits once Posted.
3. Stock Movement History (US-18 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/StockMovementsController.cs`.
   - `GET /api/stock-movements/medicine/{medicineId}?fromDate=...&toDate=...`: return movements across the medicine's batches with `MovementDate`, `MovementType` + display label (`Receipt -> Received`, `Sale -> Sold`, `Adjustment/WriteOff -> Adjusted`, `Cancellation -> Cancelled`, `Return -> Returned`), `QuantityChange`, `BatchNumber`, `PerformedByName`, `Notes`.
4. Alerts (US-09, US-10 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
   - Create `Controllers/AlertsController.cs` and `Services/AlertService.cs`.
   - `GET /api/alerts/low-stock`: active medicines where sum of non-expired `RemainingQuantity` (`ExpiryDate > Today`) `<= ReorderLevel`. Include `AvailableQuantity`, `ReorderLevel`, `SuggestedOrderQty`, and `?export=pdf` for `"Print reorder list"`.
   - `GET /api/alerts/expiry`: batches with `RemainingQuantity > 0` where `ExpiryDate <= Today` (`"Expired"`) OR `ExpiryDate <= Today.AddDays(settings.NearExpiryDays)` (`"Near expiry"` with `DaysRemaining`). Support `?export=pdf|xlsx` matching screen rows & totals.
5. Reports & Dashboard (F10 — enforce exact RBAC & match Figma Reports Suite + Admin Dashboard!):
   - Create `Controllers/ReportsController.cs`, `Controllers/DashboardController.cs`, `Services/ReportService.cs`, and `DTOs/Reports/`.
   - `GET /api/reports/daily-sales?date=...&export=pdf|xlsx` (US-15 — `[Authorize(Roles = "Administrator,Pharmacist")]`; 403 for Cashier):
     * Exclude `Cancelled` sales; subtract returns (`TotalRefund`) (BR-12).
     * Return `SalesCount`, `TotalRevenue`, `TotalsByPaymentMethod` (Cash, Mobile money, Bank transfer), `ItemsSoldPerMedicine`, and `"No sales on this date"` empty message when 0.
   - `GET /api/reports/monthly-sales?year=...&month=...&export=pdf|xlsx` (US-16 — `[Authorize(Roles = "Administrator")]`; 403 for Pharmacist & Cashier):
     * Medicine sales sorted by revenue DESC, `MonthlyTotal`, `TopMedicine`, `"No data"` indicator, PDF/Excel export.
   - `GET /api/reports/stock-value?categoryId=...&export=pdf|xlsx` (US-17 — `[Authorize(Roles = "Administrator")]`; 403 for Pharmacist & Cashier):
     * Per active medicine: `TotalAvailableQuantity` (non-expired) and `StockValue = SUM(RemainingQuantity * CostPrice)` + `GrandTotalStockValue`, category filter, PDF/Excel export.
   - `GET /api/reports/purchases?supplierId=...&fromDate=...&toDate=...&export=pdf|xlsx` (US-32 — `[Authorize(Roles = "Administrator")]`; 403 for Pharmacist & Cashier):
     * POs with status, ordered qty, received qty, total received cost (`MedicineBatches.CostPrice * QuantityReceived`), `"No data"` indicator, PDF/Excel export.
   - `GET /api/dashboard/summary` (US-19 — `[Authorize(Roles = "Administrator")]`; 403 for Pharmacist & Cashier):
     * Return all widgets shown in Figma Admin Dashboard (`4:221`): `TodaySalesTotal`, `TodayReceiptsCount`, `TodayReturnsCount`, `LowStockCount`, `NearExpiryBatchesCount`, `ActiveMedicinesCount`, `CategoriesCount`, `SuppliersCount`, `PendingDraftPoCount`, `SevenDayRevenueTrend` (last 7 days), `TopAlertsPreview`, and `RecentCounterSales`.
   - `GET /api/reports/my-shift-summary?fromDate=...&toDate=...` (US-31 — `[Authorize(Roles = "Cashier")]` scoped strictly to `currentUser.UserId`):
     * Count of `Completed` sales by that cashier, totals per `PaymentMethod`, returns against that cashier's own sales (`CustomerReturns.SaleId -> Sales.UserId`), excluding cancelled sales, plus printable summary DTO.
6. Update `BACKEND_TRACKER.md` ticking `[x]` for US-08, US-09, US-10, US-15, US-16, US-17, US-18, US-19, US-28, US-31, US-32 after Swagger verification.
```
