export interface PaymentMethodTotal { paymentMethod: string; amount: number }
export interface MedicineSalesLine { medicineId: number; medicineName: string; quantitySold: number; revenue: number }
export interface DailyRevenuePoint { date: string; invoiceCount: number; netSales: number }

export interface DailySalesReport {
  date: string; invoiceCount: number; grossSales: number; refunds: number; netSales: number;
  payments: PaymentMethodTotal[]; medicines: MedicineSalesLine[]; message: string | null;
}
export interface MonthlySalesReport {
  year: number; month: number; invoiceCount: number; grossSales: number; refunds: number; netSales: number;
  medicines: MedicineSalesLine[]; days: DailyRevenuePoint[]; message: string | null;
}
export interface StockValueLine {
  medicineId: number; medicineName: string; categoryId: number; categoryName: string;
  totalQuantity: number; availableQuantity: number; value: number;
}
export interface StockValueReport {
  generatedAt: string; categoryId: number | null; totalValue: number; lines: StockValueLine[]; message: string | null;
}
export interface PurchaseOrderReportLine {
  purchaseOrderId: number; orderDate: string; status: string;
  orderedQuantity: number; orderedCost: number; receivedQuantity: number; receivedCost: number;
}
export interface PurchaseSupplierGroup {
  supplierId: number; supplier: string; orderCount: number;
  orderedQuantity: number; orderedCost: number; receivedQuantity: number; receivedCost: number;
  orders: PurchaseOrderReportLine[];
}
export interface PurchaseReport {
  fromDate: string; toDate: string; orderCount: number;
  orderedQuantity: number; orderedCost: number; receivedQuantity: number; receivedCost: number;
  suppliers: PurchaseSupplierGroup[]; message: string | null;
}
export interface ShiftSummary {
  date: string; invoiceCount: number; totalSales: number; refunds: number; netSales: number;
  payments: PaymentMethodTotal[];
}

export interface AlertPreviewItem { type: string; message: string }
export interface RecentSaleItem { saleId: number; saleDate: string; totalAmount: number; status: string }
export interface DashboardSummary {
  todaySales: number; todayInvoiceCount: number; lowStockCount: number; expiredBatchesCount: number;
  nearExpiryBatchesCount: number; todayReceiptsCount: number;
  pendingApprovalPurchaseOrders: number; awaitingReceiptPurchaseOrders: number;
  last7Days: DailyRevenuePoint[]; alertPreview: AlertPreviewItem[]; recentSales: RecentSaleItem[];
}

export interface LowStockItem {
  medicineId: number; medicineName: string; availableQuantity: number; reorderLevel: number; suggestedOrderQuantity: number;
}
export interface LowStockAlert { generatedAt: string; count: number; items: LowStockItem[]; message: string | null }
export interface ExpiryAlertItem {
  batchId: number; medicineId: number; medicineName: string; batchNumber: string;
  expiryDate: string; remainingQuantity: number; daysToExpiry: number; status: 'Expired' | 'Near expiry' | string;
}
export interface ExpiryAlert {
  generatedAt: string; nearExpiryDays: number; expiredCount: number; nearExpiryCount: number;
  items: ExpiryAlertItem[]; message: string | null;
}

export interface StockMovementLine {
  movementId: number; movementDate: string; movementType: string; label: string; quantityChange: number;
  batchId: number; batchNumber: string; userId: number | null; username: string | null; notes: string | null;
}
export interface MovementHistory {
  medicineId: number; medicineName: string; fromDate: string | null; toDate: string | null;
  currentStock: number; movements: StockMovementLine[];
}

export interface StockAdjustmentDetail { adjustmentDetailId: number; batchId: number; batchNumber: string; quantityChange: number }
export interface StockAdjustment {
  adjustmentId: number; performedBy: number; performedByName: string; adjustmentDate: string;
  adjustmentType: string; reason: string; details: StockAdjustmentDetail[];
}
export type AdjustmentType = 'Damage' | 'Expiry' | 'Loss' | 'Correction';
export interface CreateStockAdjustmentRequest {
  adjustmentType: AdjustmentType; reason: string; details: { batchId: number; quantityChange: number }[];
}

export interface StocktakeLine {
  stocktakeDetailId: number; batchId: number; medicineId: number; medicineName: string; batchNumber: string;
  expiryDate: string; systemQuantity: number; countedQuantity: number | null; variance: number | null;
}
export interface StocktakeSummary {
  stocktakeId: number; stocktakeDate: string; status: string; postedAt: string | null; totalLines: number; countedLines: number;
}
export interface Stocktake extends StocktakeSummary { lines: StocktakeLine[] }

export interface CategoryOption { categoryId: number; categoryName: string; description: string | null; isActive: boolean }
export type ExportFormat = 'pdf' | 'xlsx';
