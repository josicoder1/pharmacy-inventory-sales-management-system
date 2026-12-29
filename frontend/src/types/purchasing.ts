export type PurchaseOrderStatus =
  | 'Draft'
  | 'Approved'
  | 'Partially received'
  | 'Received'
  | 'Cancelled';

export interface PurchaseOrderLineRequest {
  medicineId: number;
  quantityOrdered: number;
  unitCost?: number | null;
}

export interface CreatePurchaseOrderRequest {
  supplierId: number;
  lines: PurchaseOrderLineRequest[];
}

export interface UpdatePurchaseOrderRequest {
  supplierId: number;
  lines: PurchaseOrderLineRequest[];
}

export interface CancelPurchaseOrderRequest {
  cancellationReason: string;
}

export interface PurchaseOrderSummaryDto {
  purchaseOrderId: number;
  orderNumber: string;
  supplierId: number;
  supplierName: string;
  orderDate: string;
  status: PurchaseOrderStatus | string;
  createdBy: number;
  createdByName: string;
  approvedBy: number | null;
  approvedByName: string | null;
  approvedDate: string | null;
  cancelledBy: number | null;
  cancelledByName: string | null;
  cancelledDate: string | null;
  cancellationReason: string | null;
  lineCount: number;
  totalQuantityOrdered: number;
  totalQuantityReceived: number;
  estimatedTotal: number;
}

export interface PurchaseOrderLineDto {
  purchaseOrderDetailId: number;
  medicineId: number;
  medicineName: string;
  genericName: string;
  strength: string;
  dosageForm: string;
  unit: string;
  quantityOrdered: number;
  quantityReceivedSoFar: number;
  outstandingQuantity: number;
  unitCost: number | null;
  lineTotal: number | null;
}

export interface LinkedReceiptSummaryDto {
  stockReceiptId: number;
  receiptNumber: string;
  supplierInvoiceNumber: string | null;
  receiptDate: string;
  totalQuantityReceived: number;
}

export interface PurchaseOrderDetailDto {
  purchaseOrderId: number;
  orderNumber: string;
  orderDate: string;
  status: PurchaseOrderStatus | string;
  pharmacyHeader: string;
  printableGeneratedAtUtc: string;
  supplierId: number;
  supplierName: string;
  supplierPhone: string;
  supplierEmail: string | null;
  supplierAddress: string | null;
  createdBy: number;
  createdByName: string;
  approvedBy: number | null;
  approvedByName: string | null;
  approvedDate: string | null;
  cancelledBy: number | null;
  cancelledByName: string | null;
  cancelledDate: string | null;
  cancellationReason: string | null;
  totalQuantityOrdered: number;
  totalQuantityReceived: number;
  totalOutstandingQuantity: number;
  estimatedTotal: number;
  lines: PurchaseOrderLineDto[];
  receipts: LinkedReceiptSummaryDto[];
}

export interface SuggestedReorderItemDto {
  medicineId: number;
  medicineName: string;
  genericName: string;
  strength: string;
  dosageForm: string;
  unit: string;
  categoryName: string;
  sellingPrice: number;
  lastUnitCost: number | null;
  reorderLevel: number;
  availableQuantity: number;
  suggestedQuantity: number;
}

export interface StockReceiptLineRequest {
  purchaseOrderDetailId?: number | null;
  medicineId: number;
  batchNumber: string;
  expiryDate: string;
  quantityReceived: number;
  costPrice: number;
}

export interface CreateStockReceiptRequest {
  supplierId: number;
  purchaseOrderId?: number | null;
  supplierInvoiceNumber?: string | null;
  notes?: string | null;
  lines: StockReceiptLineRequest[];
}

export interface StockReceiptSummaryDto {
  stockReceiptId: number;
  receiptNumber: string;
  supplierId: number;
  supplierName: string;
  purchaseOrderId: number | null;
  orderNumber: string | null;
  supplierInvoiceNumber: string | null;
  receiptDate: string;
  receivedBy: number;
  receivedByName: string;
  notes: string | null;
  lineCount: number;
  totalQuantityReceived: number;
  totalCost: number;
}

export interface StockReceiptLineDto {
  stockReceiptDetailId: number;
  purchaseOrderDetailId: number | null;
  medicineId: number;
  medicineName: string;
  genericName: string;
  strength: string;
  dosageForm: string;
  unit: string;
  batchId: number | null;
  batchNumber: string;
  expiryDate: string;
  quantityReceived: number;
  remainingQuantity: number;
  costPrice: number;
  lineCostTotal: number;
}

export interface StockReceiptDetailDto {
  stockReceiptId: number;
  receiptNumber: string;
  supplierId: number;
  supplierName: string;
  purchaseOrderId: number | null;
  orderNumber: string | null;
  purchaseOrderStatus: string | null;
  supplierInvoiceNumber: string | null;
  receiptDate: string;
  receivedBy: number;
  receivedByName: string;
  notes: string | null;
  totalQuantityReceived: number;
  totalCost: number;
  lines: StockReceiptLineDto[];
}

export interface SupplierOption {
  supplierId: number;
  supplierName: string;
  phoneNumber: string;
  email: string | null;
  address: string | null;
  isActive: boolean;
}

export interface MedicineOption {
  medicineId: number;
  categoryId: number;
  categoryName: string;
  medicineName: string;
  genericName: string;
  strength: string;
  dosageForm: string;
  unit: string;
  sellingPrice: number;
  reorderLevel: number;
  isPrescriptionOnly: boolean;
  isActive: boolean;
}
