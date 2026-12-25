import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  CheckCircle2,
  PackagePlus,
  Pencil,
  Plus,
  Printer,
  RotateCcw,
  Trash2,
  XCircle,
} from 'lucide-react';
import { ApiError } from '../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  ConfirmDialog,
  DataTable,
  InputField,
  SelectField,
  StatCard,
  useToast,
  type Column,
} from '../../components/ui';
import { useAuth } from '../../context/AuthContext';
import type {
  PurchaseOrderDetailDto,
  PurchaseOrderSummaryDto,
  SupplierOption,
} from '../../types/purchasing';
import { CancelPurchaseOrderModal } from './CancelPurchaseOrderModal';
import { PurchaseOrderPrintModal } from './PurchaseOrderPrintModal';
import { purchasingApi } from './purchasingApi';
import { formatDateTime, formatEtb, poStatusBadgeTone } from './purchasingUtils';
import './purchasing.css';

interface StatusChip {
  label: string;
  value: string;
}

const STATUS_CHIPS: StatusChip[] = [
  { label: 'All Orders', value: '' },
  { label: 'Draft', value: 'Draft' },
  { label: 'Approved', value: 'Approved' },
  { label: 'Partially Received', value: 'Partially received' },
  { label: 'Receivable', value: 'Approved,Partially received' },
  { label: 'Received', value: 'Received' },
  { label: 'Cancelled', value: 'Cancelled' },
];

export function PurchaseOrdersPage() {
  const navigate = useNavigate();
  const { session } = useAuth();
  const { showToast } = useToast();
  const isAdmin = session?.role === 'Administrator';

  const [orders, setOrders] = useState<PurchaseOrderSummaryDto[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierOption[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Filters
  const [statusFilter, setStatusFilter] = useState('');
  const [supplierFilter, setSupplierFilter] = useState('');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');

  // Detail / Print modal
  const [detailOrder, setDetailOrder] = useState<PurchaseOrderDetailDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Action states
  const [approveTarget, setApproveTarget] = useState<PurchaseOrderSummaryDto | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<PurchaseOrderSummaryDto | null>(null);
  const [cancelTarget, setCancelTarget] = useState<PurchaseOrderSummaryDto | null>(null);
  const [actionLoading, setActionLoading] = useState(false);

  const loadSuppliers = useCallback(async () => {
    try {
      const list = await purchasingApi.getAllSuppliers();
      setSuppliers(list);
    } catch {
      // Non-blocking filter metadata
    }
  }, []);

  const loadOrders = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const list = await purchasingApi.getPurchaseOrders({
        status: statusFilter || undefined,
        supplierId: supplierFilter || undefined,
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
      });
      setOrders(list);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to load purchase orders.');
    } finally {
      setLoading(false);
    }
  }, [fromDate, statusFilter, supplierFilter, toDate]);

  useEffect(() => {
    void loadSuppliers();
  }, [loadSuppliers]);

  useEffect(() => {
    void loadOrders();
  }, [loadOrders]);

  const stats = useMemo(() => {
    const draftCount = orders.filter((o) => o.status === 'Draft').length;
    const receivableCount = orders.filter(
      (o) => o.status === 'Approved' || o.status === 'Partially received',
    ).length;
    const totalValue = orders
      .filter((o) => o.status !== 'Cancelled')
      .reduce((acc, o) => acc + o.estimatedTotal, 0);
    return {
      total: orders.length,
      draftCount,
      receivableCount,
      totalValue,
    };
  }, [orders]);

  const handleOpenDetail = async (id: number) => {
    setDetailLoading(true);
    setDetailOrder(null);
    try {
      const detail = await purchasingApi.getPurchaseOrderById(id);
      setDetailOrder(detail);
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Failed to load order details.', 'error');
    } finally {
      setDetailLoading(false);
    }
  };

  const handleApproveConfirm = async (target: { purchaseOrderId: number; orderNumber: string }) => {
    setActionLoading(true);
    try {
      const updated = await purchasingApi.approvePurchaseOrder(target.purchaseOrderId);
      showToast(`Purchase order ${target.orderNumber} approved.`, 'success');
      setApproveTarget(null);
      if (detailOrder?.purchaseOrderId === updated.purchaseOrderId) {
        setDetailOrder(updated);
      }
      await loadOrders();
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Failed to approve purchase order.', 'error');
    } finally {
      setActionLoading(false);
    }
  };

  const handleCancelConfirm = async (purchaseOrderId: number, cancellationReason: string) => {
    setActionLoading(true);
    try {
      const updated = await purchasingApi.cancelPurchaseOrder(purchaseOrderId, {
        cancellationReason,
      });
      showToast(`Purchase order ${updated.orderNumber} cancelled.`, 'info');
      setCancelTarget(null);
      if (detailOrder?.purchaseOrderId === updated.purchaseOrderId) {
        setDetailOrder(updated);
      }
      await loadOrders();
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Failed to cancel purchase order.', 'error');
    } finally {
      setActionLoading(false);
    }
  };

  const handleDeleteConfirm = async () => {
    if (!deleteTarget) return;
    setActionLoading(true);
    try {
      await purchasingApi.deletePurchaseOrder(deleteTarget.purchaseOrderId);
      showToast(`Draft purchase order ${deleteTarget.orderNumber} deleted.`, 'info');
      setDeleteTarget(null);
      await loadOrders();
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Failed to delete draft order.', 'error');
    } finally {
      setActionLoading(false);
    }
  };

  const resetFilters = () => {
    setStatusFilter('');
    setSupplierFilter('');
    setFromDate('');
    setToDate('');
  };

  const columns: Column<PurchaseOrderSummaryDto>[] = [
    {
      key: 'orderNumber',
      header: 'PO #',
      className: 'po-nowrap',
      render: (row) => (
        <button
          type="button"
          className="link-btn mono po-nowrap"
          onClick={() => void handleOpenDetail(row.purchaseOrderId)}
        >
          {row.orderNumber}
        </button>
      ),
    },
    {
      key: 'supplier',
      header: 'Supplier',
      render: (row) => (
        <div>
          <div style={{ fontWeight: 600 }}>{row.supplierName}</div>
          <div className="text-muted" style={{ fontSize: 11.5 }}>
            By {row.createdByName}
          </div>
        </div>
      ),
    },
    {
      key: 'orderDate',
      header: 'Order Date',
      render: (row) => <span className="text-subtle">{formatDateTime(row.orderDate)}</span>,
    },
    {
      key: 'status',
      header: 'Status',
      render: (row) => <Badge tone={poStatusBadgeTone(row.status)}>{row.status}</Badge>,
    },
    {
      key: 'progress',
      header: 'Received / Ordered',
      className: 'po-num-cell',
      render: (row) => (
        <span className="mono">
          {row.totalQuantityReceived} / {row.totalQuantityOrdered} ({row.lineCount} lines)
        </span>
      ),
    },
    {
      key: 'estimatedTotal',
      header: 'Est. Total',
      className: 'po-num-cell',
      render: (row) => <span className="mono">{formatEtb(row.estimatedTotal)}</span>,
    },
    {
      key: 'actions',
      header: 'Actions',
      render: (row) => {
        const isDraft = row.status === 'Draft';
        const isReceivable = row.status === 'Approved' || row.status === 'Partially received';
        const canAdminCancel = isAdmin && (row.status === 'Draft' || row.status === 'Approved');

        return (
          <div className="po-action-row">
            <Button
              variant="ghost"
              size="sm"
              onClick={() => void handleOpenDetail(row.purchaseOrderId)}
              title="View & Print PO"
              aria-label={`View and print ${row.orderNumber}`}
            >
              <Printer size={14} /> View
            </Button>

            <Button
              variant="secondary"
              size="sm"
              disabled={!isDraft}
              title={isDraft ? 'Edit Draft PO' : 'Only Draft orders can be edited (BR-16)'}
              onClick={() => navigate(`/purchase-orders/${row.purchaseOrderId}/edit`)}
            >
              <Pencil size={13} /> Edit
            </Button>

            {isReceivable && (
              <Button
                variant="tint"
                size="sm"
                onClick={() => navigate(`/receive-stock?poId=${row.purchaseOrderId}`)}
              >
                <PackagePlus size={13} /> Receive
              </Button>
            )}

            {isAdmin && isDraft && (
              <Button
                variant="primary"
                size="sm"
                onClick={() => setApproveTarget(row)}
              >
                <CheckCircle2 size={13} /> Approve
              </Button>
            )}

            {canAdminCancel && (
              <Button
                variant="danger"
                size="sm"
                onClick={() => setCancelTarget(row)}
              >
                <XCircle size={13} /> Cancel
              </Button>
            )}

            {isDraft && (
              <Button
                variant="ghost"
                size="sm"
                onClick={() => setDeleteTarget(row)}
                title="Delete Draft PO"
                aria-label={`Delete ${row.orderNumber}`}
              >
                <Trash2 size={14} color="var(--color-error)" />
              </Button>
            )}
          </div>
        );
      },
    },
  ];

  return (
    <div className="form-stack">
      <div className="card-header" style={{ marginBottom: 0 }}>
        <div>
          <h2 className="page-title">Purchase Orders</h2>
          <p className="text-muted">
            Plan supplier replenishment, auto-fill low-stock drafts, and track receiving progress.
          </p>
        </div>
        <div className="po-action-row">
          <Button variant="secondary" onClick={() => navigate('/receive-stock')}>
            <PackagePlus size={15} /> Receive Stock
          </Button>
          <Button variant="primary" onClick={() => navigate('/purchase-orders/new')}>
            <Plus size={15} /> New Draft PO
          </Button>
        </div>
      </div>

      {!isAdmin && (
        <AlertBanner tone="info" title="Pharmacist purchasing view">
          You can create, edit, delete Draft POs, print orders, and receive approved deliveries. Only Administrators can approve or cancel purchase orders.
        </AlertBanner>
      )}

      <div className="po-kpi-grid" style={{ marginBottom: 0 }}>
        <StatCard label="Matching Orders" value={orders.length} subtitle="Filtered result set" />
        <StatCard
          label="Pending Approval (Draft)"
          value={stats.draftCount}
          subtitle={isAdmin ? 'Awaiting Administrator approval' : 'Editable before approval'}
        />
        <StatCard
          label="Ready to Receive"
          value={stats.receivableCount}
          subtitle="Approved or partially received"
        />
        <StatCard
          label="Active Order Value"
          value={<span className="mono" style={{ fontSize: 20 }}>{formatEtb(stats.totalValue)}</span>}
          subtitle="Excludes cancelled orders"
        />
      </div>

      <div className="card form-stack">
        <div className="po-filter-pills">
          {STATUS_CHIPS.map((chip) => (
            <button
              key={chip.label}
              type="button"
              className={`po-filter-pill ${statusFilter === chip.value ? 'po-filter-pill-active' : ''}`}
              onClick={() => setStatusFilter(chip.value)}
            >
              {chip.label}
            </button>
          ))}
        </div>

        <div className="filter-grid">
          <SelectField
            label="Supplier"
            value={supplierFilter}
            onChange={(e) => setSupplierFilter(e.target.value)}
          >
            <option value="">All Suppliers</option>
            {suppliers.map((sup) => (
              <option key={sup.supplierId} value={sup.supplierId}>
                {sup.supplierName} {!sup.isActive ? '(Inactive)' : ''}
              </option>
            ))}
          </SelectField>

          <InputField
            label="From Date"
            type="date"
            value={fromDate}
            onChange={(e) => setFromDate(e.target.value)}
          />

          <InputField
            label="To Date"
            type="date"
            value={toDate}
            onChange={(e) => setToDate(e.target.value)}
          />

          <div className="field">
            <span className="field-label">&nbsp;</span>
            <Button variant="secondary" onClick={resetFilters}>
              <RotateCcw size={14} /> Reset Filters
            </Button>
          </div>
        </div>
      </div>

      {error && (
        <AlertBanner tone="danger" title="Could not load purchase orders">
          {error}
        </AlertBanner>
      )}

      <DataTable
        columns={columns}
        rows={orders}
        rowKey={(row) => row.purchaseOrderId}
        loading={loading}
        emptyTitle="No purchase orders match these filters"
        emptyDescription="Create a new Draft PO or reset your active filters."
      />

      <PurchaseOrderPrintModal
        order={detailOrder}
        loading={detailLoading}
        isAdmin={isAdmin}
        actionLoading={actionLoading}
        onClose={() => setDetailOrder(null)}
        onApprove={(order) => void handleApproveConfirm(order)}
        onRequestCancel={(order) =>
          setCancelTarget({
            ...order,
            lineCount: order.lines.length,
          })
        }
        onGoToReceive={(order) => {
          setDetailOrder(null);
          navigate(`/receive-stock?poId=${order.purchaseOrderId}`);
        }}
      />

      <ConfirmDialog
        open={Boolean(approveTarget)}
        title={`Approve ${approveTarget?.orderNumber ?? ''}?`}
        variant="primary"
        confirmLabel="Approve Purchase Order"
        loading={actionLoading}
        message={
          approveTarget ? (
            <>
              Approving <strong>{approveTarget.orderNumber}</strong> for{' '}
              <strong>{approveTarget.supplierName}</strong> locks edits and allows stock deliveries to be received against it.
            </>
          ) : null
        }
        onConfirm={() => {
          if (approveTarget) void handleApproveConfirm(approveTarget);
        }}
        onCancel={() => setApproveTarget(null)}
      />

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        title={`Delete Draft ${deleteTarget?.orderNumber ?? ''}?`}
        variant="danger"
        confirmLabel="Delete Draft"
        loading={actionLoading}
        message={
          deleteTarget ? (
            <>
              Permanently remove draft purchase order <strong>{deleteTarget.orderNumber}</strong>? This only works while status is Draft.
            </>
          ) : null
        }
        onConfirm={() => void handleDeleteConfirm()}
        onCancel={() => setDeleteTarget(null)}
      />

      <CancelPurchaseOrderModal
        order={cancelTarget}
        loading={actionLoading}
        onConfirm={handleCancelConfirm}
        onClose={() => setCancelTarget(null)}
      />
    </div>
  );
}
