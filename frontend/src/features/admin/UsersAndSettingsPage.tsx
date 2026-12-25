import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Plus } from 'lucide-react';
import { ApiError, apiRequest } from '../../api/client';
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
import { useAuth } from '../../context/AuthContext';
import type { RoleResponse, SystemSettingsResponse, UserResponse } from '../../types/admin';

export function UsersAndSettingsPage() {
  const { session, refreshPharmacyHeader } = useAuth();
  const { showToast } = useToast();

  // Users state
  const [users, setUsers] = useState<UserResponse[]>([]);
  const [roles, setRoles] = useState<RoleResponse[]>([]);
  const [loadingUsers, setLoadingUsers] = useState(true);
  const [usersError, setUsersError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');

  // Create / Edit User modal
  const [modalOpen, setModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<UserResponse | null>(null);
  const [formUsername, setFormUsername] = useState('');
  const [formFullName, setFormFullName] = useState('');
  const [formRoleId, setFormRoleId] = useState('');
  const [formPassword, setFormPassword] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [savingUser, setSavingUser] = useState(false);

  // Confirm status toggle
  const [statusTarget, setStatusTarget] = useState<UserResponse | null>(null);
  const [togglingStatus, setTogglingStatus] = useState(false);

  // Settings state
  const [settingsLoaded, setSettingsLoaded] = useState(false);
  const [vatRate, setVatRate] = useState('15.00');
  const [nearExpiryDays, setNearExpiryDays] = useState('90');
  const [maxCashierDiscount, setMaxCashierDiscount] = useState('5.00');
  const [receiptHeader, setReceiptHeader] = useState('');
  const [settingsMeta, setSettingsMeta] = useState<{ updatedByName: string | null; updatedAt: string } | null>(null);
  const [settingsError, setSettingsError] = useState<string | null>(null);
  const [savingSettings, setSavingSettings] = useState(false);

  const loadRoles = useCallback(async () => {
    try {
      const data = await apiRequest<RoleResponse[]>('/api/users/roles');
      setRoles(data);
    } catch {
      // Handled by users error banner
    }
  }, []);

  const loadUsers = useCallback(async () => {
    setLoadingUsers(true);
    setUsersError(null);
    try {
      const data = await apiRequest<UserResponse[]>('/api/users', {
        query: {
          search: search.trim() || undefined,
          roleId: roleFilter || undefined,
          isActive: statusFilter === '' ? undefined : statusFilter,
        },
      });
      setUsers(data);
    } catch (err) {
      setUsersError(err instanceof ApiError ? err.message : 'Failed to load staff accounts.');
    } finally {
      setLoadingUsers(false);
    }
  }, [roleFilter, search, statusFilter]);

  const loadSettings = useCallback(async () => {
    setSettingsError(null);
    try {
      const s = await apiRequest<SystemSettingsResponse>('/api/settings');
      setVatRate(s.vatRate.toFixed(2));
      setNearExpiryDays(String(s.nearExpiryDays));
      setMaxCashierDiscount(s.maxCashierDiscount.toFixed(2));
      setReceiptHeader(s.receiptHeader ?? '');
      setSettingsMeta({ updatedByName: s.updatedByName, updatedAt: s.updatedAt });
      setSettingsLoaded(true);
    } catch (err) {
      setSettingsError(err instanceof ApiError ? err.message : 'Failed to load system settings.');
    }
  }, []);

  useEffect(() => {
    void loadRoles();
    void loadSettings();
  }, [loadRoles, loadSettings]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadUsers();
    }, 200);
    return () => window.clearTimeout(timer);
  }, [loadUsers]);

  function openCreateModal() {
    setEditingUser(null);
    setFormUsername('');
    setFormFullName('');
    setFormRoleId(roles[0] ? String(roles[0].roleId) : '');
    setFormPassword('');
    setFormError(null);
    setModalOpen(true);
  }

  function openEditModal(user: UserResponse) {
    setEditingUser(user);
    setFormUsername(user.username);
    setFormFullName(user.fullName);
    setFormRoleId(String(user.roleId));
    setFormPassword('');
    setFormError(null);
    setModalOpen(true);
  }

  async function handleSaveUser(e: FormEvent) {
    e.preventDefault();
    setFormError(null);

    if (formUsername.trim().length < 3) {
      setFormError('Username must be at least 3 characters long.');
      return;
    }
    if (!formFullName.trim()) {
      setFormError('Full name is required.');
      return;
    }
    if (!formRoleId) {
      setFormError('Please select a role.');
      return;
    }
    if (!editingUser && formPassword.length < 8) {
      setFormError('Password must be at least 8 characters long.');
      return;
    }

    setSavingUser(true);
    try {
      if (editingUser) {
        await apiRequest<UserResponse>(`/api/users/${editingUser.userId}`, {
          method: 'PUT',
          body: {
            username: formUsername.trim(),
            fullName: formFullName.trim(),
            roleId: Number(formRoleId),
          },
        });
        showToast('Staff account updated.', 'success');
      } else {
        await apiRequest<UserResponse>('/api/users', {
          method: 'POST',
          body: {
            username: formUsername.trim(),
            fullName: formFullName.trim(),
            roleId: Number(formRoleId),
            password: formPassword,
          },
        });
        showToast('Staff account created.', 'success');
      }
      setModalOpen(false);
      await loadUsers();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Unable to save staff account.');
    } finally {
      setSavingUser(false);
    }
  }

  async function handleConfirmStatusToggle() {
    if (!statusTarget) return;
    setTogglingStatus(true);
    try {
      await apiRequest<UserResponse>(`/api/users/${statusTarget.userId}/status`, {
        method: 'PATCH',
        body: { isActive: !statusTarget.isActive },
      });
      showToast(
        `${statusTarget.fullName} has been ${statusTarget.isActive ? 'deactivated' : 'reactivated'}.`,
        'success',
      );
      setStatusTarget(null);
      await loadUsers();
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Unable to update user status.', 'error');
      setStatusTarget(null);
    } finally {
      setTogglingStatus(false);
    }
  }

  async function handleSaveSettings(e: FormEvent) {
    e.preventDefault();
    setSettingsError(null);

    const vat = Number(vatRate);
    const days = Number(nearExpiryDays);
    const discount = Number(maxCashierDiscount);

    if (Number.isNaN(vat) || vat < 0 || vat > 100) {
      setSettingsError('VAT Rate must be between 0 and 100.');
      return;
    }
    if (!Number.isInteger(days) || days < 1 || days > 365) {
      setSettingsError('Near-Expiry Alert Threshold must be a whole number between 1 and 365 days.');
      return;
    }
    if (Number.isNaN(discount) || discount < 0 || discount > 100) {
      setSettingsError('Max Cashier Discount must be between 0 and 100.');
      return;
    }
    if (receiptHeader.trim().length > 250) {
      setSettingsError('Receipt Header cannot exceed 250 characters.');
      return;
    }

    setSavingSettings(true);
    try {
      const updated = await apiRequest<SystemSettingsResponse>('/api/settings', {
        method: 'PUT',
        body: {
          vatRate: vat,
          nearExpiryDays: days,
          maxCashierDiscount: discount,
          receiptHeader: receiptHeader.trim() || null,
        },
      });
      setVatRate(updated.vatRate.toFixed(2));
      setNearExpiryDays(String(updated.nearExpiryDays));
      setMaxCashierDiscount(updated.maxCashierDiscount.toFixed(2));
      setReceiptHeader(updated.receiptHeader ?? '');
      setSettingsMeta({ updatedByName: updated.updatedByName, updatedAt: updated.updatedAt });
      await refreshPharmacyHeader();
      showToast('System settings saved and cache refreshed.', 'success');
    } catch (err) {
      setSettingsError(err instanceof ApiError ? err.message : 'Failed to save system settings.');
    } finally {
      setSavingSettings(false);
    }
  }

  const columns: Column<UserResponse>[] = [
    {
      key: 'fullName',
      header: 'Full Name',
      render: (u) => <span style={{ fontWeight: 500 }}>{u.fullName}</span>,
    },
    {
      key: 'username',
      header: 'Username',
      render: (u) => <span className="mono">{u.username}</span>,
    },
    {
      key: 'role',
      header: 'Role',
      render: (u) => u.roleName,
    },
    {
      key: 'status',
      header: 'Status',
      render: (u) => (
        <Badge tone={u.isActive ? 'success' : 'neutral'}>
          {u.isActive ? 'Active' : 'Inactive'}
        </Badge>
      ),
    },
    {
      key: 'action',
      header: 'Action',
      render: (u) => {
        const isSelf = session?.userId === u.userId;
        return (
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <button type="button" className="link-btn" onClick={() => openEditModal(u)}>
              Edit
            </button>
            {!isSelf && (
              <>
                <span className="text-muted">·</span>
                <button
                  type="button"
                  className={`link-btn ${u.isActive ? 'link-btn-danger' : ''}`}
                  onClick={() => setStatusTarget(u)}
                >
                  {u.isActive ? 'Deactivate' : 'Reactivate'}
                </button>
              </>
            )}
          </div>
        );
      },
    },
  ];

  return (
    <div className="admin-grid">
      {/* Left: Staff Accounts */}
      <section className="form-stack">
        <div className="card-header" style={{ marginBottom: 0 }}>
          <h2 className="section-title">Staff Accounts</h2>
          <Button variant="primary" onClick={openCreateModal}>
            <Plus size={16} />
            Add Staff Account
          </Button>
        </div>

        <div className="card" style={{ padding: 14 }}>
          <div className="filter-grid">
            <InputField
              label="Search Staff"
              placeholder="Name or username…"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <SelectField
              label="Role"
              value={roleFilter}
              onChange={(e) => setRoleFilter(e.target.value)}
            >
              <option value="">All Roles</option>
              {roles.map((r) => (
                <option key={r.roleId} value={r.roleId}>
                  {r.roleName}
                </option>
              ))}
            </SelectField>
            <SelectField
              label="Status"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
            >
              <option value="">All Statuses</option>
              <option value="true">Active</option>
              <option value="false">Inactive</option>
            </SelectField>
          </div>
        </div>

        {usersError && (
          <AlertBanner tone="danger" title="Error loading users">
            {usersError}
          </AlertBanner>
        )}

        <DataTable
          columns={columns}
          rows={users}
          rowKey={(u) => u.userId}
          loading={loadingUsers}
          emptyTitle="No staff accounts found"
          emptyDescription="Try clearing your filters or create a new staff account."
        />
      </section>

      {/* Right: Pharmacy Policy Settings */}
      <aside className="card form-stack">
        <div>
          <h2 className="section-title" style={{ marginBottom: 4 }}>
            Pharmacy Policy Settings
          </h2>
          <p className="text-muted">Applies across POS sales, alerts, and printed receipts.</p>
        </div>

        {settingsError && (
          <AlertBanner tone="danger" title="Settings error">
            {settingsError}
          </AlertBanner>
        )}

        <form className="form-stack" onSubmit={(e) => void handleSaveSettings(e)} noValidate>
          <InputField
            label="VAT Rate (%)"
            type="number"
            step="0.01"
            min="0"
            max="100"
            className="mono"
            value={vatRate}
            onChange={(e) => setVatRate(e.target.value)}
            helperText="0% to 100% · Applies to future sales"
            disabled={!settingsLoaded || savingSettings}
          />

          <InputField
            label="Near-Expiry Alert Threshold (Days)"
            type="number"
            step="1"
            min="1"
            max="365"
            className="mono"
            value={nearExpiryDays}
            onChange={(e) => setNearExpiryDays(e.target.value)}
            helperText="1 to 365 days"
            disabled={!settingsLoaded || savingSettings}
          />

          <InputField
            label="Max Cashier Discount (%)"
            type="number"
            step="0.01"
            min="0"
            max="100"
            className="mono"
            value={maxCashierDiscount}
            onChange={(e) => setMaxCashierDiscount(e.target.value)}
            helperText="Higher discounts require Pharmacist/Admin approval"
            disabled={!settingsLoaded || savingSettings}
          />

          <InputField
            label="Receipt Header"
            maxLength={250}
            value={receiptHeader}
            onChange={(e) => setReceiptHeader(e.target.value)}
            helperText="Printed at top of receipts"
            disabled={!settingsLoaded || savingSettings}
          />

          <div>
            <Button type="submit" variant="primary" disabled={!settingsLoaded || savingSettings}>
              {savingSettings ? 'Saving…' : 'Save Settings'}
            </Button>
          </div>
        </form>

        {settingsMeta && (
          <div className="field-helper" style={{ borderTop: '1px solid var(--color-surface-subtle)', paddingTop: 10 }}>
            Last updated {new Date(settingsMeta.updatedAt).toLocaleString()}
            {settingsMeta.updatedByName ? ` by ${settingsMeta.updatedByName}` : ''}
          </div>
        )}
      </aside>

      {/* Create / Edit Staff Modal */}
      <Modal
        open={modalOpen}
        title={editingUser ? 'Edit Staff Account' : 'Add Staff Account'}
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button variant="secondary" onClick={() => setModalOpen(false)} disabled={savingUser}>
              Cancel
            </Button>
            <Button variant="primary" type="submit" form="user-form" disabled={savingUser}>
              {savingUser ? 'Saving…' : editingUser ? 'Save Changes' : 'Create Account'}
            </Button>
          </>
        }
      >
        <form id="user-form" className="form-stack" onSubmit={(e) => void handleSaveUser(e)} noValidate>
          {formError && <AlertBanner tone="danger">{formError}</AlertBanner>}

          <InputField
            label="Full Name"
            placeholder="e.g. Selamawit Tesfaye"
            value={formFullName}
            onChange={(e) => setFormFullName(e.target.value)}
            disabled={savingUser}
          />

          <InputField
            label="Username"
            placeholder="e.g. selamawit.t"
            className="mono"
            value={formUsername}
            onChange={(e) => setFormUsername(e.target.value)}
            helperText="Must be unique (3–50 characters)"
            disabled={savingUser}
          />

          <SelectField
            label="Role"
            value={formRoleId}
            onChange={(e) => setFormRoleId(e.target.value)}
            disabled={savingUser}
          >
            {roles.map((r) => (
              <option key={r.roleId} value={r.roleId}>
                {r.roleName}
              </option>
            ))}
          </SelectField>

          {!editingUser && (
            <InputField
              label="Initial Password"
              type="password"
              placeholder="Minimum 8 characters"
              value={formPassword}
              onChange={(e) => setFormPassword(e.target.value)}
              helperText="Staff can change this later from the sidebar Password button"
              disabled={savingUser}
            />
          )}
        </form>
      </Modal>

      {/* Confirm Deactivate / Reactivate */}
      <ConfirmDialog
        open={Boolean(statusTarget)}
        title={statusTarget?.isActive ? 'Deactivate Staff Account' : 'Reactivate Staff Account'}
        variant={statusTarget?.isActive ? 'danger' : 'primary'}
        confirmLabel={statusTarget?.isActive ? 'Deactivate' : 'Reactivate'}
        loading={togglingStatus}
        onCancel={() => setStatusTarget(null)}
        onConfirm={() => void handleConfirmStatusToggle()}
        message={
          statusTarget?.isActive ? (
            <>
              Are you sure you want to deactivate <strong>{statusTarget.fullName}</strong>? They will
              be blocked from signing in, while historical sales and audit records remain intact.
            </>
          ) : (
            <>
              Reactivate <strong>{statusTarget?.fullName}</strong> so they can sign in again?
            </>
          )
        }
      />
    </div>
  );
}
