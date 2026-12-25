import { useCallback, useEffect, useState } from 'react';
import { Pencil, Plus, Power, Trash2 } from 'lucide-react';
import { ApiError } from '../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  ConfirmDialog,
  DataTable,
  InputField,
  Modal,
  TextAreaField,
  useToast,
  type Column,
} from '../../components/ui';
import {
  createSupplier,
  deleteSupplier,
  getSuppliers,
  updateSupplier,
  updateSupplierStatus,
} from './masterDataApi';
import type { SaveSupplierRequest, SupplierResponse } from './types';

const emptyForm: SaveSupplierRequest = {
  supplierName: '',
  phoneNumber: '',
  email: '',
  address: '',
  isActive: true,
};

export function SuppliersPage() {
  const { showToast } = useToast();
  const [suppliers, setSuppliers] = useState<SupplierResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState<string | null>(null);
  const [search, setSearch] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<SupplierResponse | null>(null);
  const [form, setForm] = useState<SaveSupplierRequest>(emptyForm);
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [statusTarget, setStatusTarget] = useState<SupplierResponse | null>(null);
  const [toggling, setToggling] = useState(false);

  const [deleteTarget, setDeleteTarget] = useState<SupplierResponse | null>(null);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setPageError(null);
    try {
      const data = await getSuppliers();
      setSuppliers(data);
    } catch (err) {
      setPageError(err instanceof ApiError ? err.message : 'Failed to load suppliers.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const filtered = suppliers.filter((s) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return [s.supplierName, s.phoneNumber, s.email ?? '', s.address ?? '']
      .some((v) => v.toLowerCase().includes(q));
  });

  function openCreate() {
    setEditing(null);
    setForm(emptyForm);
    setFormError(null);
    setModalOpen(true);
  }

  function openEdit(supplier: SupplierResponse) {
    setEditing(supplier);
    setForm({
      supplierName: supplier.supplierName,
      phoneNumber: supplier.phoneNumber,
      email: supplier.email ?? '',
      address: supplier.address ?? '',
      isActive: supplier.isActive,
    });
    setFormError(null);
    setModalOpen(true);
  }

  async function handleSave(e: React.FormEvent) {
    e.preventDefault();
    setFormError(null);

    const name = form.supplierName.trim();
    const phone = form.phoneNumber.trim();
    if (!name) {
      setFormError('Supplier name is required.');
      return;
    }
    if (!phone) {
      setFormError('Phone number is required.');
      return;
    }

    const payload: SaveSupplierRequest = {
      supplierName: name,
      phoneNumber: phone,
      email: form.email?.trim() || null,
      address: form.address?.trim() || null,
      isActive: form.isActive,
    };

    setSaving(true);
    try {
      if (editing) {
        await updateSupplier(editing.supplierId, payload);
        showToast('Supplier updated.', 'success');
      } else {
        await createSupplier(payload);
        showToast('Supplier created.', 'success');
      }
      setModalOpen(false);
      await load();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Unable to save supplier.');
    } finally {
      setSaving(false);
    }
  }

  async function handleToggleStatus() {
    if (!statusTarget) return;
    setToggling(true);
    try {
      await updateSupplierStatus(statusTarget.supplierId, { isActive: !statusTarget.isActive });
      showToast(
        `${statusTarget.supplierName} ${statusTarget.isActive ? 'deactivated' : 'reactivated'}.`,
        'success',
      );
      setStatusTarget(null);
      await load();
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Unable to update supplier status.', 'error');
      setStatusTarget(null);
    } finally {
      setToggling(false);
    }
  }

  async function handleDelete() {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await deleteSupplier(deleteTarget.supplierId);
      showToast('Supplier deleted.', 'success');
      setDeleteTarget(null);
      await load();
    } catch (err) {
      const message = err instanceof ApiError ? err.message : 'Unable to delete supplier.';
      showToast(message, 'error');
      if (err instanceof ApiError && err.status === 409) setPageError(message);
      setDeleteTarget(null);
    } finally {
      setDeleting(false);
    }
  }

  const columns: Column<SupplierResponse>[] = [
    { key: 'name', header: 'Supplier Name', render: (row) => <span style={{ fontWeight: 500 }}>{row.supplierName}</span> },
    { key: 'phone', header: 'Phone', render: (row) => <span className="mono">{row.phoneNumber}</span> },
    { key: 'email', header: 'Email', render: (row) => <span className="text-muted">{row.email || '—'}</span> },
    {
      key: 'status',
      header: 'Status',
      render: (row) => <Badge tone={row.isActive ? 'success' : 'neutral'}>{row.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    {
      key: 'action',
      header: 'Action',
      render: (row) => (
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <Button variant="ghost" size="sm" onClick={() => openEdit(row)}><Pencil size={14} /> Edit</Button>
          <Button variant="ghost" size="sm" onClick={() => setStatusTarget(row)}>
            <Power size={14} /> {row.isActive ? 'Deactivate' : 'Reactivate'}
          </Button>
          <Button variant="ghost" size="sm" onClick={() => setDeleteTarget(row)}><Trash2 size={14} /> Delete</Button>
        </div>
      ),
    },
  ];

  return (
    <div style={{ display: 'grid', gap: 16 }}>
      {pageError && <AlertBanner tone="danger" title="Suppliers issue">{pageError}</AlertBanner>}

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 16, marginBottom: 16, flexWrap: 'wrap' }}>
          <div>
            <h2 className="section-title">Approved Suppliers</h2>
            <p className="text-muted" style={{ marginTop: 4 }}>
              Manage pharmaceutical wholesalers and contact details linked to purchase orders and deliveries.
            </p>
          </div>
          <Button onClick={openCreate}><Plus size={16} /> Add Supplier</Button>
        </div>

        <div style={{ marginBottom: 16, maxWidth: 360 }}>
          <InputField label="Search suppliers" placeholder="Search name, phone, email" value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>

        <DataTable
          columns={columns}
          rows={filtered}
          rowKey={(row) => row.supplierId}
          loading={loading}
          emptyTitle="No suppliers found"
          emptyDescription="Add a supplier to use in purchase orders and stock receiving."
        />
      </div>

      <Modal
        open={modalOpen}
        title={editing ? 'Edit Supplier' : 'Add Supplier'}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)} disabled={saving}>Cancel</Button>
            <Button type="submit" form="supplier-form" disabled={saving}>{saving ? 'Saving...' : editing ? 'Save Changes' : 'Create Supplier'}</Button>
          </>
        }
      >
        <form id="supplier-form" className="form-stack" onSubmit={handleSave}>
          {formError && <AlertBanner tone="danger">{formError}</AlertBanner>}
          <InputField label="Supplier name" value={form.supplierName} onChange={(e) => setForm((p) => ({ ...p, supplierName: e.target.value }))} placeholder="e.g. EPSS (Haramaya Hub)" required />
          <InputField label="Phone number" value={form.phoneNumber} onChange={(e) => setForm((p) => ({ ...p, phoneNumber: e.target.value }))} placeholder="+251-..." required />
          <InputField label="Email" type="email" value={form.email ?? ''} onChange={(e) => setForm((p) => ({ ...p, email: e.target.value }))} placeholder="Optional email" />
          <TextAreaField label="Address" value={form.address ?? ''} onChange={(e) => setForm((p) => ({ ...p, address: e.target.value }))} placeholder="Optional address" rows={3} />
          <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
            <input type="checkbox" checked={form.isActive} onChange={(e) => setForm((p) => ({ ...p, isActive: e.target.checked }))} />
            Active supplier
          </label>
          <p className="text-muted" style={{ fontSize: 12 }}>
            Soft deactivation keeps transaction history (BR-14). Deactivated suppliers cannot be used for new receiving.
          </p>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(statusTarget)}
        title={statusTarget?.isActive ? 'Deactivate supplier' : 'Reactivate supplier'}
        message={statusTarget ? <span>{statusTarget.isActive ? 'Deactivate' : 'Reactivate'} <strong>{statusTarget.supplierName}</strong>? {statusTarget.isActive ? 'This preserves history but prevents new use (BR-14).' : 'This supplier will be available again.'}</span> : null}
        confirmLabel={statusTarget?.isActive ? 'Deactivate' : 'Reactivate'}
        variant={statusTarget?.isActive ? 'danger' : 'primary'}
        loading={toggling}
        onConfirm={() => void handleToggleStatus()}
        onCancel={() => setStatusTarget(null)}
      />

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        title="Delete supplier"
        message={deleteTarget ? <span>Delete <strong>{deleteTarget.supplierName}</strong>? If linked to purchase orders or stock receipts, deletion will be blocked (BR-14).</span> : null}
        confirmLabel="Delete Supplier"
        variant="danger"
        loading={deleting}
        onConfirm={() => void handleDelete()}
        onCancel={() => setDeleteTarget(null)}
      />
    </div>
  );
}
