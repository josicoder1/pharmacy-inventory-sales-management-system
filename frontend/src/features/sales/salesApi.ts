import { apiRequest } from '../../api/client';
import type { SystemSettingsResponse, UserResponse } from '../../types/admin';
import type {
  CancelSaleRequest,
  CancelSaleResponse,
  CreateReturnRequest,
  CreateSaleRequest,
  MedicineAvailability,
  MedicineCatalogItem,
  ReturnResponse,
  ReturnableSale,
  SaleDetailFull,
  SaleReceiptResponse,
  SaleResponse,
  SaleSummary,
  SalesHistoryFilters,
} from './salesTypes';

export const salesApi = {
  getSettings: () => apiRequest<SystemSettingsResponse>('/api/settings'),

  searchMedicines: (search: string) =>
    apiRequest<MedicineCatalogItem[]>('/api/medicines', {
      query: { search: search.trim() || undefined },
    }),

  getMedicineAvailability: (medicineId: number) =>
    apiRequest<MedicineAvailability>(`/api/medicines/${medicineId}/availability`),

  createSale: (payload: CreateSaleRequest) =>
    apiRequest<SaleResponse>('/api/sales', {
      method: 'POST',
      body: payload,
    }),

  getSales: (filters: SalesHistoryFilters = {}) =>
    apiRequest<SaleSummary[]>('/api/sales', {
      query: {
        fromDate: filters.fromDate || undefined,
        toDate: filters.toDate || undefined,
        cashierUserId: filters.cashierUserId || undefined,
        status: filters.status || undefined,
        receiptNumber: filters.receiptNumber?.trim() || undefined,
      },
    }),

  getSaleById: (saleId: number) =>
    apiRequest<SaleDetailFull>(`/api/sales/${saleId}`),

  getReceipt: (saleId: number, reprint: boolean) =>
    apiRequest<SaleReceiptResponse>(`/api/sales/${saleId}/receipt`, {
      query: { reprint },
    }),

  cancelSale: (saleId: number, payload: CancelSaleRequest) =>
    apiRequest<CancelSaleResponse>(`/api/sales/${saleId}/cancel`, {
      method: 'POST',
      body: payload,
    }),

  getReturnableByReceipt: (receiptNumber: string) =>
    apiRequest<ReturnableSale>(
      `/api/sales/by-receipt/${encodeURIComponent(receiptNumber.trim())}/returnable`,
    ),

  createReturn: (payload: CreateReturnRequest) =>
    apiRequest<ReturnResponse>('/api/returns', {
      method: 'POST',
      body: payload,
    }),

  getUsersForAdminFilter: () => apiRequest<UserResponse[]>('/api/users'),
};
