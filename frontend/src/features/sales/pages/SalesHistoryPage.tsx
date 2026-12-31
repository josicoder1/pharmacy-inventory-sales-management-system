import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Eye, Plus, Printer, RotateCcw, XCircle } from 'lucide-react';
import { ApiError } from '../../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  DataTable,
  InputField,
  SelectField,
  type Column,
} from '../../../components/ui';
import { useAuth } from '../../../context/AuthContext';
import { CancelSaleModal } from '../components/CancelSaleModal';
import { ReturnSaleModal } from '../components/ReturnSaleModal';
import { SaleDetailsModal } from '../components/SaleDetailsModal';
import { salesApi } from '../salesApi';
import type { SaleSummary, SalesHistoryFilters } from '../salesTypes';
import { formatDateTime, formatEtb, isSameUtcDay, saleStatusTone } from '../salesUtils';
import '../sales.css';

export function SalesHistoryPage() {
  const navigate = useNavigate();
  const { session } = useAuth();

  const isCashier = session?.role === 'Cashier';
  const isAdmin = session?.role === 'Administrator';
  const canManagePostSale = session?.role === 'Administrator' || session?.role === 'Pharmacist';

  const [filters, setFilters] = useState<SalesHistoryFilters>({
    fromDate: '',
    toDate: '',
    cashierUserId: '',
    status: '',
    receiptNumber: '',
  });

  const [sales, setSales] = useState<SaleSummary[]>([]);
  const [cashierOptions, setCashierOptions] = useState<{ value: string; label: string }[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [detailSaleId, setDetailSaleId] = useState<number | null>(null);
  const [cancelTarget, setCancelTarget] = useState<SaleSummary | null>(null);
  const [returnModalOpen, setReturnModalOpen] = useState(false);
  const [returnReceiptPrefill, setReturnReceiptPrefill] = useState('');

  const loadSales = useCallback(async (activeFilters: SalesHistoryFilters) => {
    setLoading(true);
    setError(null);
    try {
      const list = await salesApi.getSales(activeFilters);
      setSales(list);

      if (!isAdmin && !isCashier) {
        const seen = new Map<number, string>();
        for (const s of list) {
          if (!seen.has(s.cashierUserId)) {
            seen.set(s.cashierUserId, s.cashierName);
          }
        }
        setCashierOptions((prev) =>
          prev.length > 0
            ? prev
            : Array.from(seen.entries()).map(([id, name]) => ({
                value: String(id),
                label: name,
              })),
        );
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to load sales history.');
    } finally {
      setLoading(false);
    }
  }, [isAdmin, isCashier]);

  useEffect(() => {
    void loadSales(filters);
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => {
    if (!isAdmin) return;
    let active = true;
    (async () => {
      try {
        const users = await salesApi.getUsersForAdminFilter();
        if (active) {
          setCashierOptions(
            users.map((u) => ({
              value: String(u.userId),
              label: `${u.fullName} (${u.roleName})`,
            })),
          );
        }
      } catch {
        // Non-critical filter list
      }
    })();
    return () => {
      active = false;
    };
  }, [isAdmin]);

  const columns: Column<SaleSummary>[] = useMemo(() => {
    const cols: Column<SaleSummary>[] = [
      {
        key: 'receiptNumber',
        header: 'Receipt #',
        render: (row) => (
          <span
            className="mono sales-receipt-cell"
            title={row.receiptNumber}
          >
            {row.receiptNumber}
          </span>
        ),
      },
      {
        key: 'saleDate',
        header: 'Date & Time',
        render: (row) => formatDateTime(row.saleDate),
      },
      ...(!isCashier
        ? [
            {
              key: 'cashierName',
              header: 'Cashier',
              render: (row: SaleSummary) => row.cashierName,
            },
          ]
        : []),
      {
        key: 'itemCount',
        header: 'Items',
        render: (row) => <span className="mono">{row.itemCount}</span>,
      },
      {
        key: 'paymentMethod',
        header: 'Payment',
        render: (row) => row.paymentMethod || '—',
      },
      {
        key: 'grandTotal',
        header: 'Grand Total',
        render: (row) => (
          <span className="mono" style={{ fontWeight: 700 }}>
            {formatEtb(row.grandTotal)}
          </span>
        ),
      },
      {
        key: 'status',
        header: 'Status',
        render: (row) => <Badge tone={saleStatusTone(row.status)}>{row.status}</Badge>,
      },
      {
        key: 'actions',
        header: 'Actions',
        render: (row) => (
          <div className="sales-actions-cell">
            <Button
              size="sm"
              variant="secondary"
              onClick={() => setDetailSaleId(row.saleId)}
              title="View full details"
            >
              <Eye size={13} />
              Details
            </Button>
            <Button
              size="sm"
              variant="ghost"
              onClick={() => navigate(`/sales/${row.saleId}/receipt?reprint=true`)}
              title="Reprint receipt"
            >
              <Printer size={13} />
              Receipt
            </Button>
            {canManagePostSale && row.status === 'Completed' && (
              <>
                <Button
                  size="sm"
                  variant="tint"
                  onClick={() => {
                    setReturnReceiptPrefill(row.receiptNumber);
                    setReturnModalOpen(true);
                  }}
                >
                  <RotateCcw size={13} />
                  Return
                </Button>
                {isSameUtcDay(row.saleDate) && (
                  <Button
                    size="sm"
                    variant="danger"
                    onClick={() => setCancelTarget(row)}
                  >
                    <XCircle size={13} />
                    Cancel
                  </Button>
                )}
              </>
            )}
          </div>
        ),
      },
    ];
    return cols;
  }, [canManagePostSale, isCashier, navigate]);

  const handleApplyFilters = (e: React.FormEvent) => {
    e.preventDefault();
    void loadSales(filters);
  };

  const handleResetFilters = () => {
    const empty: SalesHistoryFilters = {
      fromDate: '',
      toDate: '',
      cashierUserId: '',
      status: '',
      receiptNumber: '',
    };
    setFilters(empty);
    void loadSales(empty);
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="section-title">
              {isCashier ? 'My Sales History' : 'Sales History & Post-Sale Actions'}
            </h2>
            <p className="text-muted">
              {isCashier
                ? 'Showing only sales recorded under your cashier account.'
                : 'Search sales, inspect FEFO allocations, reprint receipts, cancel same-day sales, or process 7-day returns.'}
            </p>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            {canManagePostSale && (
              <Button
                variant="secondary"
                onClick={() => {
                  setReturnReceiptPrefill('');
                  setReturnModalOpen(true);
                }}
              >
                <RotateCcw size={15} />
                Return by Receipt #
              </Button>
            )}
            <Button variant="primary" onClick={() => navigate('/pos')}>
              <Plus size={15} />
              New Sale (POS)
            </Button>
          </div>
        </div>

        <form onSubmit={handleApplyFilters} className="sales-filters-grid">
          <InputField
            label="Receipt #"
            placeholder="Search receipt..."
            value={filters.receiptNumber ?? ''}
            onChange={(e) => setFilters((f) => ({ ...f, receiptNumber: e.target.value }))}
          />
          <InputField
            label="From Date"
            type="date"
            value={filters.fromDate ?? ''}
            onChange={(e) => setFilters((f) => ({ ...f, fromDate: e.target.value }))}
          />
          <InputField
            label="To Date"
            type="date"
            value={filters.toDate ?? ''}
            onChange={(e) => setFilters((f) => ({ ...f, toDate: e.target.value }))}
          />
          <SelectField
            label="Status"
            value={filters.status ?? ''}
            onChange={(e) => setFilters((f) => ({ ...f, status: e.target.value }))}
          >
            <option value="">All Statuses</option>
            <option value="Completed">Completed</option>
            <option value="Cancelled">Cancelled</option>
          </SelectField>
          {!isCashier && (
            <SelectField
              label="Cashier"
              value={filters.cashierUserId ?? ''}
              onChange={(e) => setFilters((f) => ({ ...f, cashierUserId: e.target.value }))}
            >
              <option value="">All Cashiers</option>
              {cashierOptions.map((opt) => (
                <option key={opt.value} value={opt.value}>
                  {opt.label}
                </option>
              ))}
            </SelectField>
          )}
          <div style={{ display: 'flex', gap: 8 }}>
            <Button type="submit" variant="primary">
              Apply
            </Button>
            <Button type="button" variant="secondary" onClick={handleResetFilters}>
              Reset
            </Button>
          </div>
        </form>
      </div>

      {error && (
        <AlertBanner tone="danger" title="Sales History Error">
          {error}
        </AlertBanner>
      )}

      <div className="card card-flush">
        <DataTable
          columns={columns}
          rows={sales}
          rowKey={(row) => row.saleId}
          loading={loading}
          emptyTitle="No sales found"
          emptyDescription="Adjust your search filters or record a new counter sale from the POS."
        />
      </div>

      <SaleDetailsModal
        saleId={detailSaleId}
        showBatchAllocations={canManagePostSale}
        onClose={() => setDetailSaleId(null)}
      />

      <CancelSaleModal
        sale={cancelTarget}
        onClose={() => setCancelTarget(null)}
        onCancelled={() => {
          setCancelTarget(null);
          void loadSales(filters);
        }}
      />

      <ReturnSaleModal
        open={returnModalOpen}
        initialReceiptNumber={returnReceiptPrefill}
        onClose={() => setReturnModalOpen(false)}
        onReturned={() => {
          void loadSales(filters);
        }}
      />
    </div>
  );
}
