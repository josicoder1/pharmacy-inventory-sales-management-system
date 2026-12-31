import { apiRequest } from '../../api/client';

export interface MedicineLite {
  medicineId: number; categoryName: string; medicineName: string; genericName: string;
  strength: string; dosageForm: string; unit: string; reorderLevel: number; isActive: boolean;
}
export interface BatchAvailability { batchId: number; batchNumber: string; expiryDate: string; remainingQuantity: number }
export interface MedicineAvailability { medicineId: number; availableQuantity: number; batches: BatchAvailability[] | null }

export const stockApi = {
  searchMedicines: (search: string) =>
    apiRequest<MedicineLite[]>('/api/medicines', { query: { search: search.trim() || undefined } }),
  getAvailability: (id: number) => apiRequest<MedicineAvailability>(`/api/medicines/${id}/availability`),
};
