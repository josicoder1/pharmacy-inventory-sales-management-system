export interface CategoryResponse {
  categoryId: number;
  categoryName: string;
  description: string | null;
  isActive: boolean;
}

export interface SaveCategoryRequest {
  categoryName: string;
  description?: string | null;
  isActive: boolean;
}

export interface SupplierResponse {
  supplierId: number;
  supplierName: string;
  phoneNumber: string;
  email: string | null;
  address: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface SaveSupplierRequest {
  supplierName: string;
  phoneNumber: string;
  email?: string | null;
  address?: string | null;
  isActive: boolean;
}

export interface UpdateSupplierStatusRequest {
  isActive: boolean;
}

export interface MedicineResponse {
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

export interface SaveMedicineRequest {
  categoryId: number;
  medicineName: string;
  genericName: string;
  strength: string;
  dosageForm: string;
  unit: string;
  sellingPrice: number;
  reorderLevel: number;
  isPrescriptionOnly: boolean;
}

export interface SetActiveRequest {
  isActive: boolean;
}

export interface BatchAvailabilityResponse {
  batchId: number;
  batchNumber: string;
  expiryDate: string;
  remainingQuantity: number;
}

export interface MedicineAvailabilityResponse {
  medicineId: number;
  availableQuantity: number;
  batches: BatchAvailabilityResponse[] | null;
}
