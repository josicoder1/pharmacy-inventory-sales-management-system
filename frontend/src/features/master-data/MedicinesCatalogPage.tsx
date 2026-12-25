import { useCallback, useEffect, useState } from 'react';
import { Eye, Pencil, Plus, Power } from 'lucide-react';
import { ApiError } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import {
  AlertBanner,
  Badge,
  Button,
  ConfirmDialog,
  DataTable,
  InputField,
  Modal,
  SelectField,
  useToast,
  type Column,
} from '../../components/ui';
import { MedicineAvailabilityDrawer } from './MedicineAvailabilityDrawer';
import { useDebouncedValue } from './useDebouncedValue';
import {
  createMedicine,
  getCategories,
  getMedicines,
  updateMedicine,
  updateMedicineStatus,
} from './masterDataApi';
import type { CategoryResponse, MedicineResponse, SaveMedicineRequest } from './types';

const dosageOptions = ['Tablet', 'Capsule', 'Syrup', 'Injection', 'Cream', 'Ointment', 'Drops', 'Inhaler', 'Suspension', 'Powder', 'Other'];
const unitOptions = ['tablet', 'capsule', 'ml', 'mg', 'vial', 'tube', 'bottle', 'sachet', 'piece', 'box'];

const emptyForm: SaveMedicineRequest = {
  categoryId: 0,
  medicineName: '',
  genericName: '',
  strength: '',
  dosageForm: '',
  unit: '',
  sellingPrice: 0,
  reorderLevel: 0,
  isPrescriptionOnly: false,
};

function toForm(m: MedicineResponse): SaveMedicineRequest {
  return {
    categoryId: m.categoryId,
    medicineName: m.medicineName,
    genericName: m.genericName,
    strength: m.strength,
    dosageForm: m.dosageForm,
    unit: m.unit,
    sellingPrice: m.sellingPrice,
    reorderLevel: m.reorderLevel,
    isPrescriptionOnly: m.isPrescriptionOnly,
  };
}

export function MedicinesCatalogPage() {
  const { session } = useAuth();
  const { showToast } = useToast();
  const role = session?.role;

  const [medicines, setMedicines] = useState<MedicineResponse[]>([]);
  const [categories, setCategories] = useState<CategoryResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [searchInput, setSearchInput] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<MedicineResponse | null>(null);
  const [form, setForm] = useState<SaveMedicineRequest>(emptyForm);
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [statusTarget, setStatusTarget] = useState<MedicineResponse | null>(null);
  const [toggling, setToggling] = useState(false);

  const [availabilityMedicine, setAvailabilityMedicine] = useState<MedicineResponse | null>(null);

  const load = useCallback(async (q?: string) => {
    setLoading(true);
    setPageError(null);
    try {
      const [meds, cats] = await Promise.all([getMedicines(q), getCategories()]);
      setMedicines(meds);
      setCategories(cats);
    } catch (err) {
      setPageError(err instanceof ApiError ? err.message : 'Failed to load medicines.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load(search);
  }, [load, search]);

  const debouncedSearch = useDebouncedValue(searchInput, 350);

  useEffect(() => {
    setSearch(debouncedSearch.trim());
  }, [debouncedSearch]);

  function openCreate() {
    setEditing(null);
    setForm({ ...emptyForm, categoryId: categories.find((c) => c.isActive)?.categoryId ?? 0 });
    setFormError(null);
    setModalOpen(true);
  }

  function openEdit(m: MedicineResponse) {
    setEditing(m);
    setForm(toForm(m));
    setFormError(null);
    setModalOpen(true);
  }

  function validate(f: SaveMedicineRequest): string | null {
    if (!f.categoryId) return 'Category is required.';
    if (!f.medicineName.trim()) return 'Medicine name is required.';
    if (!f.genericName.trim()) return 'Generic name is required.';
    if (!f.strength.trim()) return 'Strength is required.';
    if (!f.dosageForm.trim()) return 'Dosage form is required.';
    if (!f.unit.trim()) return 'Unit is required.';
    if (Number.isNaN(Number(f.sellingPrice)) || Number(f.sellingPrice) < 0) return 'Selling price must be 0 or greater.';
    if (Number.isNaN(Number(f.reorderLevel)) || Number(f.reorderLevel) < 0 || !Number.isInteger(Number(f.reorderLevel))) return 'Reorder level must be a whole number (0 or greater).';
    return null;
  }

  async function handleSave(e: React.FormEvent) {
    e.preventDefault();
    setFormError(null);
    const errMsg = validate(form);
    if (errMsg) { setFormError(errMsg); return; }

    // BR-01 client-side friendly precheck (server still authoritative)
    const duplicate = medicines.find((m) =>
      m.medicineId !== (editing?.medicineId ?? -1) &&
      m.medicineName.trim().toLowerCase() === form.medicineName.trim().toLowerCase() &&
      m.strength.trim().toLowerCase() === form.strength.trim().toLowerCase() &&
      m.dosageForm.trim().toLowerCase() === form.dosageForm.trim().toLowerCase()
    );
    if (duplicate) {
      setFormError('A medicine with the same Name + Strength + Dosage Form already exists (BR-01).');
      return;
    }

    if (editing && Number(editing.sellingPrice) !== Number(form.sellingPrice)) {
      const ok = window.confirm(
        `Selling price changed from ${editing.sellingPrice} to ${form.sellingPrice}. This is a price-change-sensitive update (logged as PRICE_CHANGE by backend audit when applicable). Continue?`
      );
      if (!ok) return;
    }

    const payload: SaveMedicineRequest = {
      ...form,
      categoryId: Number(form.categoryId),
      medicineName: form.medicineName.trim(),
      genericName: form.genericName.trim(),
      strength: form.strength.trim(),
      dosageForm: form.dosageForm.trim(),
      unit: form.unit.trim(),
      sellingPrice: Number(form.sellingPrice),
      reorderLevel: Number(form.reorderLevel),
    };

    setSaving(true);
    try {
      if (editing) {
        await updateMedicine(editing.medicineId, payload);
        showToast('Medicine updated.', 'success');
      } else {
        await createMedicine(payload);
        showToast('Medicine created.', 'success');
      }
      setModalOpen(false);
      await load(search);
    } catch (err) {
      const msg = err instanceof ApiError ? err.message : 'Unable to save medicine.';
      setFormError(msg);
      if (err instanceof ApiError && err.status === 409) {
        // keep inline (BR-01 duplicate)
      }
    } finally {
      setSaving(false);
    }
  }

  async function handleToggleStatus() {
    if (!statusTarget) return;
    setToggling(true);
    try {
      await updateMedicineStatus(statusTarget.medicineId, { isActive: !statusTarget.isActive });
      showToast(`${statusTarget.medicineName} ${statusTarget.isActive ? 'deactivated' : 'reactivated'}.`, 'success');
      setStatusTarget(null);
      await load(search);
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Unable to update medicine status.', 'error');
      setStatusTarget(null);
    } finally {
      setToggling(false);
    }
  }

  const columns: Column<MedicineResponse>[] = [
    {
      key: 'medicine',
      header: 'Medicine (Name · Strength · Form)',
      render: (row) => (
        <div>
          <div style={{ fontWeight: 500 }}>{row.medicineName} <span className="text-muted">{row.strength}</span></div>
          <div className="text-muted" style={{ fontSize: 12 }}>{row.dosageForm} · {row.unit}</div>
        </div>
      ),
    },
    { key: 'generic', header: 'Generic', render: (row) => <span className="text-muted">{row.genericName}</span> },
    { key: 'category', header: 'Category', render: (row) => row.categoryName },
    { key: 'price', header: 'Price (ETB)', render: (row) => <div className="mono" style={{ textAlign: 'right' }}>{Number(row.sellingPrice).toFixed(2)}</div> },
    { key: 'reorder', header: 'Reorder', render: (row) => <div className="mono" style={{ textAlign: 'right' }}>{row.reorderLevel}</div> },
    { key: 'rx', header: 'Rx', render: (row) => <Badge tone={row.isPrescriptionOnly ? 'warning' : 'neutral'}>{row.isPrescriptionOnly ? 'Prescription' : 'OTC'}</Badge> },
    { key: 'status', header: 'Status', render: (row) => <Badge tone={row.isActive ? 'success' : 'neutral'}>{row.isActive ? 'Active' : 'Inactive'}</Badge> },
    {
      key: 'action',
      header: 'Action',
      render: (row) => (
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <Button variant="ghost" size="sm" onClick={() => setAvailabilityMedicine(row)}><Eye size={14} /> View</Button>
          <Button variant="ghost" size="sm" onClick={() => openEdit(row)}><Pencil size={14} /> Edit</Button>
          <Button variant="ghost" size="sm" onClick={() => setStatusTarget(row)}><Power size={14} /> {row.isActive ? 'Deactivate' : 'Reactivate'}</Button>
        </div>
      ),
    },
  ];

  return (
    <div style={{ display: 'grid', gap: 16 }}>
      {pageError && <AlertBanner tone="danger" title="Medicines issue">{pageError}</AlertBanner>}

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 16, marginBottom: 16, flexWrap: 'wrap' }}>
          <div>
            <h2 className="section-title">Medicines Master Catalog</h2>
            <p className="text-muted" style={{ marginTop: 4 }}>
              Manage medicine master data. Name + Strength + Dosage Form must be unique (BR-01).
            </p>
          </div>
          <Button onClick={openCreate}><Plus size={16} /> Add Medicine</Button>
        </div>

        <div style={{ marginBottom: 16, maxWidth: 420 }}>
          <InputField
            label="Search catalog"
            placeholder="Search by name, generic, strength, dosage form"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
          />
        </div>

        <DataTable
          columns={columns}
          rows={medicines}
          rowKey={(row) => row.medicineId}
          loading={loading}
          emptyTitle="No medicines found"
          emptyDescription="Try a different search, or add a medicine to the catalog."
        />
      </div>

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Edit Medicine' : 'Add Medicine'}
        size="lg"
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)} disabled={saving}>Cancel</Button>
            <Button type="submit" form="medicine-form" disabled={saving}>{saving ? 'Saving...' : editing ? 'Save Changes' : 'Create Medicine'}</Button>
          </>
        }
      >
        <form id="medicine-form" className="form-stack" onSubmit={handleSave}>
          {formError && <AlertBanner tone="danger">{formError}</AlertBanner>}

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 12 }}>
            <InputField label="Medicine name" value={form.medicineName} onChange={(e) => setForm((p) => ({ ...p, medicineName: e.target.value }))} placeholder="e.g. Amoxicillin" required />
            <InputField label="Generic name" value={form.genericName} onChange={(e) => setForm((p) => ({ ...p, genericName: e.target.value }))} placeholder="e.g. Amoxicillin" required />
            <InputField label="Strength" value={form.strength} onChange={(e) => setForm((p) => ({ ...p, strength: e.target.value }))} placeholder="e.g. 500 mg" required />
            <SelectField label="Category" value={String(form.categoryId || '')} onChange={(e) => setForm((p) => ({ ...p, categoryId: Number(e.target.value) || 0 }))}>
              <option value="">Select category</option>
              {categories.filter((c) => c.isActive || c.categoryId === form.categoryId).map((c) => (
                <option key={c.categoryId} value={String(c.categoryId)}>{c.categoryName}{c.isActive ? '' : ' (Inactive)'}</option>
              ))}
            </SelectField>
            <SelectField label="Dosage form" value={form.dosageForm} onChange={(e) => setForm((p) => ({ ...p, dosageForm: e.target.value }))}>
              <option value="">Select dosage form</option>
              {dosageOptions.map((d) => <option key={d} value={d}>{d}</option>)}
            </SelectField>
            <SelectField label="Unit" value={form.unit} onChange={(e) => setForm((p) => ({ ...p, unit: e.target.value }))}>
              <option value="">Select unit</option>
              {unitOptions.map((u) => <option key={u} value={u}>{u}</option>)}
            </SelectField>
            <InputField label="Selling price (ETB)" type="number" min={0} step="0.01" value={String(form.sellingPrice)} onChange={(e) => setForm((p) => ({ ...p, sellingPrice: Number(e.target.value) }))} />
            <InputField label="Reorder level" type="number" min={0} step="1" value={String(form.reorderLevel)} onChange={(e) => setForm((p) => ({ ...p, reorderLevel: Number(e.target.value) }))} />
          </div>

          <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
            <input type="checkbox" checked={form.isPrescriptionOnly} onChange={(e) => setForm((p) => ({ ...p, isPrescriptionOnly: e.target.checked }))} />
            Prescription-only medicine (Rx)
          </label>

          <p className="text-muted" style={{ fontSize: 12 }}>
            Status is controlled via Activate/Deactivate action. Price changes are audit-sensitive (backend logs PRICE_CHANGE when applicable).
          </p>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(statusTarget)}
        title={statusTarget?.isActive ? 'Deactivate medicine' : 'Reactivate medicine'}
        message={statusTarget ? <span>{statusTarget.isActive ? 'Deactivate' : 'Reactivate'} <strong>{statusTarget.medicineName}</strong>? {statusTarget.isActive ? 'It will be hidden from normal active use but history remains.' : 'It will become active again.'}</span> : null}
        confirmLabel={statusTarget?.isActive ? 'Deactivate' : 'Reactivate'}
        variant={statusTarget?.isActive ? 'danger' : 'primary'}
        loading={toggling}
        onConfirm={() => void handleToggleStatus()}
        onCancel={() => setStatusTarget(null)}
      />

      <MedicineAvailabilityDrawer
        open={Boolean(availabilityMedicine)}
        medicine={availabilityMedicine}
        canSeeBatches={role === 'Administrator' || role === 'Pharmacist'}
        onClose={() => setAvailabilityMedicine(null)}
      />
    </div>
  );
}
