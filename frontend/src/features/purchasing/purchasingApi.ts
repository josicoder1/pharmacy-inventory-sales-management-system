import { apiRequest } from '../../api/client';
import type {
  CancelPurchaseOrderRequest,
  CreatePurchaseOrderRequest,
  CreateStockReceiptRequest,
  MedicineOption,
  PurchaseOrderDetailDto,
  PurchaseOrderSummaryDto,
  StockReceiptDetailDto,
  StockReceiptSummaryDto,
  SuggestedReorderItemDto,
  SupplierOption,
  UpdatePurchaseOrderRequest,
} from '../../types/purchasing';

export interface PurchaseOrderFilterParams {
  status?: string;
  supplierId?: number | string;
  fromDate?: string;
  toDate?: string;
}

export interface StockReceiptFilterParams {
  supplierId?: number | string;
  purchaseOrderId?: number | string;
  fromDate?: string;
  toDate?: string;
}

export const purchasingApi = {
  getPurchaseOrders(filters: PurchaseOrderFilterParams = {}): Promise<PurchaseOrderSummaryDto[]> {
    return apiRequest<PurchaseOrderSummaryDto[]>('/api/purchase-orders', {
      query: {
        status: filters.status,
        supplierId: filters.supplierId,
        fromDate: filters.fromDate,
        toDate: filters.toDate,
      },
    });
  },

  getReceivablePurchaseOrders(): Promise<PurchaseOrderDetailDto[]> {
    return apiRequest<PurchaseOrderDetailDto[]>('/api/purchase-orders/receivable');
  },

  getPurchaseOrderById(id: number): Promise<PurchaseOrderDetailDto> {
    return apiRequest<PurchaseOrderDetailDto>(`/api/purchase-orders/${id}`);
  },

  getSuggestedReorder(): Promise<SuggestedReorderItemDto[]> {
    return apiRequest<SuggestedReorderItemDto[]>('/api/purchase-orders/suggested-reorder');
  },

  createPurchaseOrder(payload: CreatePurchaseOrderRequest): Promise<PurchaseOrderDetailDto> {
    return apiRequest<PurchaseOrderDetailDto>('/api/purchase-orders', {
      method: 'POST',
      body: payload,
    });
  },

  updatePurchaseOrder(
    id: number,
    payload: UpdatePurchaseOrderRequest,
  ): Promise<PurchaseOrderDetailDto> {
    return apiRequest<PurchaseOrderDetailDto>(`/api/purchase-orders/${id}`, {
      method: 'PUT',
      body: payload,
    });
  },

  deletePurchaseOrder(id: number): Promise<void> {
    return apiRequest<void>(`/api/purchase-orders/${id}`, {
      method: 'DELETE',
    });
  },

  approvePurchaseOrder(id: number): Promise<PurchaseOrderDetailDto> {
    return apiRequest<PurchaseOrderDetailDto>(`/api/purchase-orders/${id}/approve`, {
      method: 'POST',
    });
  },

  cancelPurchaseOrder(
    id: number,
    payload: CancelPurchaseOrderRequest,
  ): Promise<PurchaseOrderDetailDto> {
    return apiRequest<PurchaseOrderDetailDto>(`/api/purchase-orders/${id}/cancel`, {
      method: 'POST',
      body: payload,
    });
  },

  getStockReceipts(filters: StockReceiptFilterParams = {}): Promise<StockReceiptSummaryDto[]> {
    return apiRequest<StockReceiptSummaryDto[]>('/api/stock-receipts', {
      query: {
        supplierId: filters.supplierId,
        purchaseOrderId: filters.purchaseOrderId,
        fromDate: filters.fromDate,
        toDate: filters.toDate,
      },
    });
  },

  getStockReceiptById(id: number): Promise<StockReceiptDetailDto> {
    return apiRequest<StockReceiptDetailDto>(`/api/stock-receipts/${id}`);
  },

  createStockReceipt(payload: CreateStockReceiptRequest): Promise<StockReceiptDetailDto> {
    return apiRequest<StockReceiptDetailDto>('/api/stock-receipts', {
      method: 'POST',
      body: payload,
    });
  },

  getActiveSuppliers(): Promise<SupplierOption[]> {
    return apiRequest<SupplierOption[]>('/api/suppliers', {
      query: { activeOnly: true },
    });
  },

  getAllSuppliers(): Promise<SupplierOption[]> {
    return apiRequest<SupplierOption[]>('/api/suppliers');
  },

  getMedicines(search?: string): Promise<MedicineOption[]> {
    return apiRequest<MedicineOption[]>('/api/medicines', {
      query: search ? { search } : undefined,
    });
  },
};
