import { useCallback, useEffect, useState } from 'react';
import { Pencil, Plus, Trash2 } from 'lucide-react';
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
import { createCategory, deleteCategory, getCategories, updateCategory } from './masterDataApi';
import { normalizeText, validateCategoryName } from './masterDataUtils';
import type { CategoryResponse, SaveCategoryRequest } from './types';

const emptyForm: SaveCategoryRequest = {
  categoryName: '',
  description: '',
  isActive: true,
};

export function CategoriesPage() {
  const { showToast } = useToast();
  const [categories, setCategories] = useState<CategoryResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState<string | null>(null);
  const [search, setSearch] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<CategoryResponse | null>(null);
  const [form, setForm] = useState<SaveCategoryRequest>(emptyForm);
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [deleteTarget, setDeleteTarget] = useState<CategoryResponse | null>(null);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setPageError(null);
    try {
      const data = await getCategories();
      setCategories(data);
    } catch (err) {
      setPageError(err instanceof ApiError ? err.message : 'Failed to load categories.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const filtered = categories.filter((c) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return (
      c.categoryName.toLowerCase().includes(q) ||
      (c.description ?? '').toLowerCase().includes(q)
    );
  });

  function openCreate() {
    setEditing(null);
    setForm(emptyForm);
    setFormError(null);
    setModalOpen(true);
  }

  function openEdit(category: CategoryResponse) {
    setEditing(category);
    setForm({
      categoryName: category.categoryName,
      description: category.description ?? '',
      isActive: category.isActive,
    });
    setFormError(null);
    setModalOpen(true);
  }

  async function handleSave(e: React.FormEvent) {
    e.preventDefault();
    setFormError(null);
    const validationError = validateCategoryName(form.categoryName);
    if (validationError) {
      setFormError(validationError);
      return;
    }

    const payload: SaveCategoryRequest = {
      categoryName: normalizeText(form.categoryName),
      description: normalizeText(form.description ?? '') || null,
      isActive: form.isActive,
    };

    setSaving(true);
    try {
      if (editing) {
        await updateCategory(editing.categoryId, payload);
        showToast('Category updated.', 'success');
      } else {
        await createCategory(payload);
        showToast('Category created.', 'success');
      }
      setModalOpen(false);
      await load();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Unable to save category.');
    } finally {
      setSaving(false);
    }
  }

  async function handleDelete() {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await deleteCategory(deleteTarget.categoryId);
      showToast('Category deleted.', 'success');
      setDeleteTarget(null);
      await load();
    } catch (err) {
      const message = err instanceof ApiError ? err.message : 'Unable to delete category.';
      showToast(message, 'error');
      if (err instanceof ApiError && err.status === 409) {
        setPageError(message);
      }
      setDeleteTarget(null);
    } finally {
      setDeleting(false);
    }
  }

  const columns: Column<CategoryResponse>[] = [
    {
      key: 'name',
      header: 'Category',
      render: (row) => <span style={{ fontWeight: 500 }}>{row.categoryName}</span>,
    },
    {
      key: 'description',
      header: 'Description',
      render: (row) => <span className="text-muted">{row.description || '—'}</span>,
    },
    {
      key: 'status',
      header: 'Status',
      render: (row) => (
        <Badge tone={row.isActive ? 'success' : 'neutral'}>
          {row.isActive ? 'Active' : 'Inactive'}
        </Badge>
      ),
    },
    {
      key: 'action',
      header: 'Action',
      render: (row) => (
        <div style={{ display: 'flex', gap: 8 }}>
          <Button variant="ghost" size="sm" onClick={() => openEdit(row)} aria-label={`Edit ${row.categoryName}`}>
            <Pencil size={14} /> Edit
          </Button>
          <Button
            variant="ghost"
            size="sm"
            onClick={() => setDeleteTarget(row)}
            aria-label={`Delete ${row.categoryName}`}
          >
            <Trash2 size={14} /> Delete
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div style={{ display: 'grid', gap: 16 }}>
      {pageError && (
        <AlertBanner tone="danger" title="Categories issue">
          {pageError}
        </AlertBanner>
      )}

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 16, marginBottom: 16, flexWrap: 'wrap' }}>
          <div>
            <h2 className="section-title">Medicine Categories</h2>
            <p className="text-muted" style={{ marginTop: 4 }}>
              Organize medicines by category. Category names must be unique (BR-01).
            </p>
          </div>
          <Button onClick={openCreate}>
            <Plus size={16} /> Add Category
          </Button>
        </div>

        <div style={{ marginBottom: 16, maxWidth: 360 }}>
          <InputField
            label="Search categories"
            placeholder="Search by name or description"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        <DataTable
          columns={columns}
          rows={filtered}
          rowKey={(row) => row.categoryId}
          loading={loading}
          emptyTitle="No categories found"
          emptyDescription="Create a category to organize your medicines catalog."
        />
      </div>

      <Modal
        open={modalOpen}
        title={editing ? 'Edit Category' : 'Add Category'}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)} disabled={saving}>
              Cancel
            </Button>
            <Button type="submit" form="category-form" disabled={saving}>
              {saving ? 'Saving...' : editing ? 'Save Changes' : 'Create Category'}
            </Button>
          </>
        }
      >
        <form id="category-form" className="form-stack" onSubmit={handleSave}>
          {formError && <AlertBanner tone="danger">{formError}</AlertBanner>}
          <InputField
            label="Category name"
            placeholder="e.g. Antibiotics"
            value={form.categoryName}
            onChange={(e) => setForm((p) => ({ ...p, categoryName: e.target.value }))}
            required
          />
          <TextAreaField
            label="Description"
            placeholder="Optional description"
            value={form.description ?? ''}
            onChange={(e) => setForm((p) => ({ ...p, description: e.target.value }))}
            rows={3}
          />
          <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
            <input
              type="checkbox"
              checked={form.isActive}
              onChange={(e) => setForm((p) => ({ ...p, isActive: e.target.checked }))}
            />
            Active category
          </label>
          <p className="text-muted" style={{ fontSize: 12 }}>
            If a category is already used by medicines, delete will be blocked (409). Use inactive status instead.
          </p>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        title="Delete category"
        message={
          deleteTarget ? (
            <span>
              Delete <strong>{deleteTarget.categoryName}</strong>? If this category is assigned to medicines,
              deletion will be blocked and you should deactivate it instead.
            </span>
          ) : null
        }
        confirmLabel="Delete Category"
        variant="danger"
        loading={deleting}
        onConfirm={() => void handleDelete()}
        onCancel={() => setDeleteTarget(null)}
      />
    </div>
  );
}
