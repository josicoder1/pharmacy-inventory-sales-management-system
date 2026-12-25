import { apiRequest } from '../../api/client';
import type {
  CategoryResponse,
  SaveCategoryRequest,
  SaveSupplierRequest,
  SupplierResponse,
  UpdateSupplierStatusRequest,
} from './types';

export function getCategories(activeOnly?: boolean) {
  return apiRequest<CategoryResponse[]>('/api/categories', {
    query: { activeOnly: activeOnly === undefined ? undefined : String(activeOnly) },
  });
}

export function createCategory(payload: SaveCategoryRequest) {
  return apiRequest<CategoryResponse>('/api/categories', {
    method: 'POST',
    body: payload,
  });
}

export function updateCategory(categoryId: number, payload: SaveCategoryRequest) {
  return apiRequest<CategoryResponse>(`/api/categories/${categoryId}`, {
    method: 'PUT',
    body: payload,
  });
}

export function deleteCategory(categoryId: number) {
  return apiRequest<void>(`/api/categories/${categoryId}`, {
    method: 'DELETE',
  });
}

export function getSuppliers(activeOnly?: boolean) {
  return apiRequest<SupplierResponse[]>('/api/suppliers', {
    query: { activeOnly: activeOnly === undefined ? undefined : String(activeOnly) },
  });
}

export function createSupplier(payload: SaveSupplierRequest) {
  return apiRequest<SupplierResponse>('/api/suppliers', {
    method: 'POST',
    body: payload,
  });
}

export function updateSupplier(supplierId: number, payload: SaveSupplierRequest) {
  return apiRequest<SupplierResponse>(`/api/suppliers/${supplierId}`, {
    method: 'PUT',
    body: payload,
  });
}

export function updateSupplierStatus(supplierId: number, payload: UpdateSupplierStatusRequest) {
  return apiRequest<void>(`/api/suppliers/${supplierId}/status`, {
    method: 'PATCH',
    body: payload,
  });
}

export function deleteSupplier(supplierId: number) {
  return apiRequest<void>(`/api/suppliers/${supplierId}`, {
    method: 'DELETE',
  });
}
