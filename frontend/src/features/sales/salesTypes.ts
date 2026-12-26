export type PaymentMethod = 'Cash' | 'Mobile money' | 'Bank transfer';

export interface MedicineCatalogItem {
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

export interface BatchAvailabilityItem {
  batchId: number;
  batchNumber: string;
  expiryDate: string;
  remainingQuantity: number;
}

export interface MedicineAvailability {
  medicineId: number;
  availableQuantity: number;
  batches: BatchAvailabilityItem[] | null;
}

export interface SaleItemInput {
  medicineId: number;
  quantity: number;
  prescriptionReferenceNumber?: string | null;
}

export interface CreateSaleRequest {
  items: SaleItemInput[];
  discountPercent: number;
  discountReason?: string | null;
  approverUsername?: string | null;
  approverPassword?: string | null;
  prescriptionReferenceNumber?: string | null;
  paymentMethod: PaymentMethod;
  amountReceived: number;
  paymentReference?: string | null;
}

export interface SaleResponse {
  saleId: number;
  receiptNumber: string;
  saleDate: string;
  subtotal: number;
  discountPercent: number;
  discountAmount: number;
  vatRate: number;
  vatAmount: number;
  grandTotal: number;
  paymentMethod: string;
  amountReceived: number;
  changeAmount: number;
}

export interface SaleReceiptItem {
  medicineName: string;
  strength: string;
  dosageForm: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface SaleReceiptResponse {
  saleId: number;
  receiptNumber: string;
  saleDate: string;
  receiptHeader: string;
  cashierUserId: number;
  cashierName: string;
  subtotal: number;
  discountPercent: number;
  discountAmount: number;
  vatRate: number;
  vatAmount: number;
  grandTotal: number;
  paymentMethod: string;
  paymentReference: string | null;
  amountReceived: number;
  changeAmount: number;
  isReprint: boolean;
  items: SaleReceiptItem[];
}

export interface SaleSummary {
  saleId: number;
  receiptNumber: string;
  saleDate: string;
  cashierUserId: number;
  cashierName: string;
  subtotal: number;
  discountPercent: number;
  discountAmount: number;
  vatAmount: number;
  grandTotal: number;
  status: 'Completed' | 'Cancelled' | string;
  paymentMethod: string;
  itemCount: number;
}

export interface SaleBatchAllocation {
  allocationId: number;
  batchId: number;
  batchNumber: string;
  expiryDate: string;
  quantityAllocated: number;
}

export interface SaleDetailLine {
  saleDetailId: number;
  medicineId: number;
  medicineName: string;
  strength: string;
  dosageForm: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  prescriptionReferenceNumber: string | null;
  batchAllocations: SaleBatchAllocation[];
}

export interface SalePayment {
  paymentId: number;
  paymentMethod: string;
  amountReceived: number;
  changeAmount: number;
  paymentReference: string | null;
  paymentDate: string;
}

export interface SaleCancellation {
  cancellationId: number;
  cancelledBy: number;
  cancelledByName: string;
  cancellationReason: string;
  cancellationDate: string;
}

export interface SaleReturnSummary {
  returnId: number;
  returnNumber: string;
  returnDate: string;
  processedBy: number;
  processedByName: string;
  returnReason: string;
  totalRefund: number;
}

export interface SaleDetailFull {
  saleId: number;
  receiptNumber: string;
  saleDate: string;
  cashierUserId: number;
  cashierName: string;
  subtotal: number;
  discountPercent: number;
  discountAmount: number;
  discountApprovedBy: number | null;
  discountApprovedByName: string | null;
  discountReason: string | null;
  vatRate: number;
  vatAmount: number;
  grandTotal: number;
  status: 'Completed' | 'Cancelled' | string;
  payment: SalePayment | null;
  cancellation: SaleCancellation | null;
  details: SaleDetailLine[];
  returns: SaleReturnSummary[];
}

export interface CancelSaleRequest {
  cancellationReason: string;
}

export interface CancelSaleResponse {
  saleId: number;
  receiptNumber: string;
  status: string;
  cancellationId: number;
  cancellationReason: string;
  cancellationDate: string;
  restoredBatchesCount: number;
  restoredTotalQuantity: number;
}

export interface ReturnableItem {
  saleDetailId: number;
  medicineId: number;
  medicineName: string;
  strength: string;
  dosageForm: string;
  unitPrice: number;
  soldQty: number;
  alreadyReturnedQty: number;
  returnableQty: number;
}

export interface ReturnableSale {
  saleId: number;
  receiptNumber: string;
  saleDate: string;
  status: string;
  isEligible: boolean;
  eligibilityReason: string | null;
  items: ReturnableItem[];
}

export interface ReturnItemInput {
  saleDetailId: number;
  quantityReturned: number;
  isUnopenedConfirmed: boolean;
}

export interface CreateReturnRequest {
  saleId: number;
  returnReason: string;
  items: ReturnItemInput[];
}

export interface ReturnDetailLine {
  returnDetailId: number;
  saleDetailId: number;
  medicineId: number;
  medicineName: string;
  batchId: number;
  batchNumber: string;
  quantityReturned: number;
  unitPrice: number;
  refundAmount: number;
  isUnopenedConfirmed: boolean;
  restockedQuantity: number;
  writeOffQuantity: number;
}

export interface ReturnResponse {
  returnId: number;
  saleId: number;
  receiptNumber: string;
  returnNumber: string;
  returnReason: string;
  returnDate: string;
  processedBy: number;
  totalRefund: number;
  details: ReturnDetailLine[];
}

export interface CartItem {
  medicine: MedicineCatalogItem;
  availableQuantity: number;
  quantity: number;
  prescriptionReferenceNumber: string;
}

export interface SalesHistoryFilters {
  fromDate?: string;
  toDate?: string;
  cashierUserId?: string;
  status?: string;
  receiptNumber?: string;
}
