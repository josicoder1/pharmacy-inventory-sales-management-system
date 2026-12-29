/** Business-rule helpers for Module 2 (Master Data & Medicine Search). */

export function normalizeText(value: string): string {
  return value.trim().replace(/\s+/g, ' ');
}

export function validateCategoryName(name: string): string | null {
  const normalized = normalizeText(name);
  if (!normalized) return 'Category name is required.';
  if (normalized.length > 100) return 'Category name must be 100 characters or fewer.';
  return null;
}

/** BR-14: supplier must have a valid contact phone number. */
export function validateSupplierForm(input: { supplierName: string; phoneNumber: string }): string | null {
  const name = normalizeText(input.supplierName);
  const phone = normalizeText(input.phoneNumber);
  if (!name) return 'Supplier name is required.';
  if (!phone) return 'Phone number is required.';
  if (phone.length < 7) return 'Phone number looks too short.';
  return null;
}

/** BR-01: medicine identity is unique by Name + Strength + Dosage Form. */
export function medicineIdentityKey(name: string, strength: string, dosageForm: string): string {
  return [name, strength, dosageForm].map((v) => normalizeText(v).toLowerCase()).join('|');
}

export function validateMedicineForm(input: {
  categoryId: number;
  medicineName: string;
  genericName: string;
  strength: string;
  dosageForm: string;
  unit: string;
  sellingPrice: number;
  reorderLevel: number;
}): string | null {
  if (!input.categoryId) return 'Category is required.';
  if (!normalizeText(input.medicineName)) return 'Medicine name is required.';
  if (!normalizeText(input.genericName)) return 'Generic name is required.';
  if (!normalizeText(input.strength)) return 'Strength is required.';
  if (!normalizeText(input.dosageForm)) return 'Dosage form is required.';
  if (!normalizeText(input.unit)) return 'Unit is required.';
  if (Number.isNaN(Number(input.sellingPrice)) || Number(input.sellingPrice) < 0) return 'Selling price must be 0 or greater.';
  if (Number.isNaN(Number(input.reorderLevel)) || Number(input.reorderLevel) < 0 || !Number.isInteger(Number(input.reorderLevel))) {
    return 'Reorder level must be a whole number (0 or greater).';
  }
  return null;
}
