import { apiRequest, downloadAuthenticatedFile } from '../../api/client';
import type {
  CategoryOption, CreateStockAdjustmentRequest, DailySalesReport, DashboardSummary, ExpiryAlert,
  ExportFormat, LowStockAlert, MonthlySalesReport, MovementHistory, PurchaseReport, ShiftSummary,
  StockAdjustment, StockValueReport, Stocktake, StocktakeSummary,
} from './types';

export const inventoryApi = {
  // Dashboard (Admin)
  getDashboard: () => apiRequest<DashboardSummary>('/api/dashboard/summary'),

  // Alerts
  getLowStock: () => apiRequest<LowStockAlert>('/api/alerts/low-stock'),
  getExpiry: () => apiRequest<ExpiryAlert>('/api/alerts/expiry'),
  exportAlert: (kind: 'low-stock' | 'expiry', format: ExportFormat) =>
    downloadAuthenticatedFile(`/api/alerts/${kind}`, `${kind}.${format}`, { export: format }),

  // Movements and adjustments
  getMovements: (medicineId: number, fromDate?: string, toDate?: string) =>
    apiRequest<MovementHistory>(`/api/medicines/${medicineId}/movements`, { query: { fromDate, toDate } }),
  getAdjustments: () => apiRequest<StockAdjustment[]>('/api/stock-adjustments'),
  createAdjustment: (body: CreateStockAdjustmentRequest) =>
    apiRequest<StockAdjustment>('/api/stock-adjustments', { method: 'POST', body }),

  // Stocktake
  listStocktakes: () => apiRequest<StocktakeSummary[]>('/api/stocktakes'),
  createStocktake: () => apiRequest<Stocktake>('/api/stocktakes', { method: 'POST' }),
  getStocktake: (id: number) => apiRequest<Stocktake>(`/api/stocktakes/${id}`),
  saveCounts: (id: number, lines: { stocktakeDetailId: number; countedQuantity: number }[]) =>
    apiRequest<Stocktake>(`/api/stocktakes/${id}/counts`, { method: 'PUT', body: { lines } }),
  postStocktake: (id: number) => apiRequest<Stocktake>(`/api/stocktakes/${id}/post`, { method: 'POST' }),

  // Reports
  getDaily: (date?: string) => apiRequest<DailySalesReport>('/api/reports/daily-sales', { query: { date } }),
  getMonthly: (year: number, month: number) =>
    apiRequest<MonthlySalesReport>('/api/reports/monthly-sales', { query: { year, month } }),
  getStockValue: (categoryId?: number) =>
    apiRequest<StockValueReport>('/api/reports/stock-value', { query: { categoryId } }),
  getPurchases: (fromDate?: string, toDate?: string) =>
    apiRequest<PurchaseReport>('/api/reports/purchases', { query: { fromDate, toDate } }),
  getShiftSummary: (date?: string) =>
    apiRequest<ShiftSummary>('/api/reports/my-shift-summary', { query: { date } }),
  exportReport: (
    report: 'daily-sales' | 'monthly-sales' | 'stock-value' | 'purchases',
    params: Record<string, string | number | undefined>,
    format: ExportFormat,
  ) => downloadAuthenticatedFile(`/api/reports/${report}`, `${report}.${format}`, { ...params, export: format }),
  getCategories: () => apiRequest<CategoryOption[]>('/api/categories'),
};
