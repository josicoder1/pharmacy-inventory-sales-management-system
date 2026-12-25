# Module 4 Frontend — Sales POS, Receipts, History, Cancellations & Returns

- **Owner:** Borifan Dabasa Erkisa
- **Branch:** `feat/fe-m4-sales-pos-returns`
- **Stories:** `US-11`, `US-12`, `US-13`, `US-14`, `US-24`, `US-25`, `US-26`, `US-27`

## Exported Pages (`index.ts`)
- `PosPage` (`/pos`)
- `SalesHistoryPage` (`/sales`)
- `ReceiptPage` (`/sales/:saleId/receipt`)

## Route Integration (`src/App.tsx`)
Replace the three `ModulePlaceholder` routes in `src/App.tsx` with:

```tsx
import { PosPage, ReceiptPage, SalesHistoryPage } from './features/sales';
```

- `/pos` → `<PosPage />` (`Administrator`, `Pharmacist`, `Cashier`)
- `/sales` → `<SalesHistoryPage />` (`Administrator`, `Pharmacist`, `Cashier`)
- `/sales/:saleId/receipt` → `<ReceiptPage />` (`Administrator`, `Pharmacist`, `Cashier`)
