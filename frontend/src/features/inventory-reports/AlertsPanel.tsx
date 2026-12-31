import { useState } from 'react';
import { AlertBanner, Badge, Button, DataTable, StatCard, type Column } from '../../components/ui';
import { ExportButtons } from './components';
import { useLoad } from './hooks';
import { inventoryApi } from './inventoryApi';
import type { ExpiryAlertItem, LowStockItem } from './types';
import './inventory.css';

const lowColumns: Column<LowStockItem>[] = [
  { key: 'name', header: 'Medicine', render: (r) => r.medicineName },
  { key: 'avail', header: 'Available', className: 'inv-num', render: (r) => r.availableQuantity },
  { key: 'reorder', header: 'Reorder level', className: 'inv-num', render: (r) => r.reorderLevel },
  { key: 'suggest', header: 'Suggested order qty', className: 'inv-num', render: (r) => <strong>{r.suggestedOrderQuantity}</strong> },
];

const expiryColumns: Column<ExpiryAlertItem>[] = [
  { key: 'name', header: 'Medicine', render: (r) => r.medicineName },
  { key: 'batch', header: 'Batch', render: (r) => <span className="mono">{r.batchNumber}</span> },
  { key: 'exp', header: 'Expiry date', render: (r) => <span className="mono">{r.expiryDate}</span> },
  { key: 'qty', header: 'Qty', className: 'inv-num', render: (r) => r.remainingQuantity },
  {
    key: 'days', header: 'Days', className: 'inv-num',
    render: (r) => (r.daysToExpiry < 0 ? `${-r.daysToExpiry} d ago` : `${r.daysToExpiry} d`),
  },
  {
    key: 'status', header: 'Status',
    render: (r) => <Badge tone={r.status === 'Expired' ? 'danger' : 'warning'}>{r.status}</Badge>,
  },
];

export function AlertsPanel() {
  const [tab, setTab] = useState<'low' | 'expiry'>('low');
  const low = useLoad(() => inventoryApi.getLowStock(), []);
  const exp = useLoad(() => inventoryApi.getExpiry(), []);
  const error = low.error ?? exp.error;

  return (
    <div className="inv-page">
      {error && <AlertBanner tone="danger">{error}</AlertBanner>}

      <div className="inv-grid-4">
        <StatCard label="Low-Stock Medicines" value={low.data?.count ?? '—'} />
        <StatCard label="Expired Batches" value={exp.data?.expiredCount ?? '—'} />
        <StatCard label="Near-Expiry Batches" value={exp.data?.nearExpiryCount ?? '—'} />
        <StatCard label="Warning Window" value={exp.data ? `${exp.data.nearExpiryDays} days` : '—'} />
      </div>

      <div className="card">
        <div className="card-header">
          <div className="inv-actions">
            <Button variant={tab === 'low' ? 'primary' : 'secondary'} size="sm" onClick={() => setTab('low')}>
              Low-Stock Reorder List
            </Button>
            <Button variant={tab === 'expiry' ? 'primary' : 'secondary'} size="sm" onClick={() => setTab('expiry')}>
              Expiry Alerts
            </Button>
          </div>
          <ExportButtons onExport={(f) => inventoryApi.exportAlert(tab === 'low' ? 'low-stock' : 'expiry', f)} />
        </div>

        {tab === 'low' ? (
          <DataTable columns={lowColumns} rows={low.data?.items ?? []} rowKey={(r) => r.medicineId}
            loading={low.loading} emptyTitle={low.data?.message ?? 'No low-stock medicines'} />
        ) : (
          <DataTable columns={expiryColumns} rows={exp.data?.items ?? []} rowKey={(r) => r.batchId}
            loading={exp.loading} emptyTitle={exp.data?.message ?? 'No expiry alerts'} />
        )}
      </div>
    </div>
  );
}
