# Module 4 — Sales POS, FEFO, Cancellations & Returns

- **Developer:** Borifan Dabasa Erkisa
- **Branch:** `feat/m4-sales-pos-returns`
- **User Stories:** `US-11`, `US-12`, `US-13`, `US-14`, `US-24`, `US-25`, `US-26`, `US-27`

---

## 1. Endpoints & Role-Based Access Control (RBAC)

| Endpoint | Method | Administrator | Pharmacist | Cashier | Story |
| :--- | :--- | :---: | :---: | :---: | :--- |
| `/api/sales` | `POST` | Yes | Yes | Yes | `US-11`, `US-24`, `US-25`, `US-27` |
| `/api/sales` | `GET` | All | All | Own only | `US-14` |
| `/api/sales/{saleId}` | `GET` | All | All | Own only | `US-14` |
| `/api/sales/{saleId}/receipt?reprint=true` | `GET` | All | All | Own only | `US-12` |
| `/api/sales/{saleId}/cancel` | `POST` | Yes | Yes | No (`403`) | `US-13` |
| `/api/sales/by-receipt/{receiptNumber}/returnable` | `GET` | Yes | Yes | No (`403`) | `US-26` |
| `/api/returns` | `POST` | Yes | Yes | No (`403`) | `US-26` |

Unauthenticated or invalid-token requests return `401 Unauthorized`.

---

## 2. Business Rules Implemented

### Multi-Item Sales & FEFO (`US-11`)
- Runs inside a single `IsolationLevel.Serializable` database transaction so concurrent cashiers cannot oversell the same batch.
- Rejects empty sales, quantities `<= 0`, inactive/missing medicines, and insufficient unexpired stock.
- Allocates stock using **First Expiry, First Out (FEFO)**: `ExpiryDate > Today && RemainingQuantity > 0`, ordered by `ExpiryDate ASC, BatchId ASC`.
- Snapshots `SaleDetails.UnitPrice` from `Medicine.SellingPrice`, records `SaleBatchAllocations`, and stages `Sale` rows in `StockMovements` (`QuantityChange < 0`).

### Financial Calculation (`BR-10`)
- `Subtotal = SUM(LineTotal)`
- `DiscountAmount = ROUND(Subtotal * DiscountPercent / 100, 2)`
- `DiscountedSubtotal = Subtotal - DiscountAmount`
- `VATAmount = ROUND(DiscountedSubtotal * VATRate / 100, 2)`
- `GrandTotal = DiscountedSubtotal + VATAmount`
- All rounding uses `decimal` with `MidpointRounding.AwayFromZero`, satisfying `CK_Sales_Totals`.

### Discount Management & Approval (`US-24`)
- Discounts must be `0..100%`.
- When a **Cashier** exceeds `SystemSettings.MaxCashierDiscount`, the API requires:
  - Non-empty `DiscountReason`
  - `ApproverUsername` and `ApproverPassword` verified server-side via `PasswordHasher.Verify`
  - Approver must be active (`IsActive == true`) and have role `Pharmacist` or `Administrator`.
- Persists `DiscountApprovedBy` and `DiscountReason` on `Sales`.

### Payment Processing (`US-25`)
- Supports `Cash`, `Mobile money`, and `Bank transfer`.
- Validates `AmountReceived >= GrandTotal`.
- `Cash` computes `ChangeAmount = AmountReceived - GrandTotal`.
- `Mobile money` and `Bank transfer` require a non-empty `PaymentReference` and set `ChangeAmount = 0`.

### Prescription Enforcement (`US-27`)
- Any medicine with `IsPrescriptionOnly == true` requires a non-empty `PrescriptionReferenceNumber` on the item or at the cart level.

### Receipts & Sales History (`US-12`, `US-14`)
- `GET /api/sales/{saleId}/receipt?reprint=true` returns `ReceiptHeader`, `ReceiptNumber`, `SaleDate`, cashier info, line items, totals, payment info, and `IsReprint` without creating a sale or deducting stock.
- `GET /api/sales` supports `fromDate`, `toDate`, `cashierUserId`, `status`, and `receiptNumber`; Cashiers are strictly filtered to their own `UserId`.

### Same-Day Cancellation (`US-13`)
- Restricted to `Administrator` and `Pharmacist` (`403` for `Cashier`).
- Requires non-empty `CancellationReason`, rejects already-cancelled sales or sales with existing returns, and enforces `SaleDate.Date == Today`.
- Sets `Status = "Cancelled"`, creates `SaleCancellations`, restores `QuantityAllocated` to each original batch in `SaleBatchAllocations`, stages `Cancellation` rows in `StockMovements`, and logs `CANCEL` via `IAuditService`.

### 7-Day Customer Returns (`US-26`)
- Restricted to `Administrator` and `Pharmacist` (`403` for `Cashier`).
- Enforces `Sale.Status == "Completed"`, `Today <= SaleDate.Date.AddDays(7)`, non-empty `ReturnReason`, `IsUnopenedConfirmed == true`, and cumulative returned quantity `<= SaleDetails.Quantity`.
- Uses original `SaleDetails.UnitPrice` for refunds.
- **Unexpired original batch (`ExpiryDate > Today`):** increments `RemainingQuantity`, sets `RestockedQuantity`, and records a `Return` stock movement.
- **Expired original batch (`ExpiryDate <= Today`):** sets `WriteOffQuantity`, does **not** restock or create a stock movement, and still includes the refund in `TotalRefund`.
- Logs `RETURN` via `IAuditService`.

---

## 3. Automated Tests
- `backend/PharmaCare.Tests/SalesServiceTests.cs` (7 tests)
- `backend/PharmaCare.Tests/Module4SalesAndReturnsTests.cs` (12+ tests)

---

## 4. Sample Swagger Payloads

### Create Sale (`POST /api/sales`)
```json
{
  "items": [
    { "medicineId": 1, "quantity": 10 },
    { "medicineId": 2, "quantity": 2, "prescriptionReferenceNumber": "RX-2026-001" }
  ],
  "discountPercent": 10,
  "discountReason": "Senior citizen discount",
  "approverUsername": "pharmacist",
  "approverPassword": "PharmaCare@123",
  "paymentMethod": "Mobile money",
  "amountReceived": 1552.50,
  "paymentReference": "MM-TXN-90812"
}
```

### Cancel Sale (`POST /api/sales/{saleId}/cancel`)
```json
{
  "cancellationReason": "Customer changed mind at counter"
}
```

### Process Return (`POST /api/returns`)
```json
{
  "saleId": 1,
  "returnReason": "Wrong dosage purchased",
  "items": [
    {
      "saleDetailId": 1,
      "quantityReturned": 2,
      "isUnopenedConfirmed": true
    }
  ]
}
```
