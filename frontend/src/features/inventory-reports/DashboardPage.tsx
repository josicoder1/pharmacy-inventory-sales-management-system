import { Link } from 'react-router-dom';
import { AlertBanner, Badge, Button, DataTable, StatCard, type BadgeTone, type Column } from '../../components/ui';
import { BarChart } from './components';
import { useLoad } from './hooks';
import { inventoryApi } from './inventoryApi';
import type { RecentSaleItem } from './types';
import { formatDateTime, formatEtb, formatMoney, shortDay } from './utils';
import './inventory.css';

function alertTone(type: string): BadgeTone {
  const t = type.toLowerCase();
  if (t.includes('near')) return 'warning';
  if (t.includes('expir')) return 'danger';
  return 'warning';
}

const saleColumns: Column<RecentSaleItem>[] = [
  { key: 'id', header: 'Sale #', render: (r) => <span className="mono">#{r.saleId}</span> },
  { key: 'date', header: 'Date', render: (r) => formatDateTime(r.saleDate) },
  { key: 'amount', header: 'Amount (ETB)', className: 'inv-num', render: (r) => formatMoney(r.totalAmount) },
  {
    key: 'status',
    header: 'Status',
    render: (r) => <Badge tone={r.status.toLowerCase().includes('cancel') ? 'danger' : 'success'}>{r.status}</Badge>,
  },
];

export function DashboardPage() {
  const { data, loading, error, reload } = useLoad(() => inventoryApi.getDashboard(), []);

  return (
    <div className="inv-page">
      <div className="inv-head">
        <div>
          <p className="text-muted">Today's sales, stock alerts and pending approvals.</p>
        </div>
        <Button variant="secondary" size="sm" onClick={reload} disabled={loading}>
          {loading ? 'Refreshing…' : 'Refresh'}
        </Button>
      </div>

      {error && <AlertBanner tone="danger">{error}</AlertBanner>}
      {loading && !data && <div className="text-muted">Loading dashboard…</div>}

      {data && (
        <>
          <div className="inv-grid-4">
            <StatCard label="Today's Sales" value={<span className="mono">{formatEtb(data.todaySales)}</span>}
              subtitle={`${data.todayInvoiceCount} invoice(s) today`} />
            <StatCard label="Low-Stock Medicines" value={data.lowStockCount} subtitle="At or below reorder level" />
            <StatCard label="Near-Expiry Batches" value={data.nearExpiryBatchesCount} subtitle="Within the warning window" />
            <StatCard label="Expired Batches" value={data.expiredBatchesCount} subtitle="Still holding stock" />
          </div>

          <div className="inv-grid-2">
            <div className="card">
              <div className="card-header">
                <h2 className="card-title">Inventory &amp; Expiry Alerts</h2>
                <Link className="btn btn-tint btn-sm" to="/alerts">View All Alerts</Link>
              </div>
              {data.alertPreview.length === 0 ? (
                <p className="text-muted">No alerts right now.</p>
              ) : (
                <ul className="inv-list">
                  {data.alertPreview.map((a, i) => (
                    <li key={i}>
                      <Badge tone={alertTone(a.type)}>{a.type.replace(/([a-z])([A-Z])/g, '$1 $2')}</Badge>
                      <span>{a.message}</span>
                    </li>
                  ))}
                </ul>
              )}
            </div>

            <div className="card">
              <div className="card-header">
                <h2 className="card-title">Recent Counter Sales</h2>
                <Link className="btn btn-primary btn-sm" to="/pos">+ New Sale (POS)</Link>
              </div>
              <DataTable columns={saleColumns} rows={data.recentSales} rowKey={(r) => r.saleId}
                emptyTitle="No sales yet" />
            </div>
          </div>

          <div className="inv-grid-2">
            <div className="card">
              <div className="card-header"><h2 className="card-title">7-Day Sales Revenue Trend</h2></div>
              <BarChart
                points={data.last7Days.map((p, i, arr) => ({
                  label: shortDay(p.date),
                  value: p.netSales,
                  highlight: i === arr.length - 1,
                }))}
              />
            </div>

            <div className="card">
              <div className="card-header"><h2 className="card-title">Admin Governance &amp; Approvals</h2></div>
              <ul className="inv-list">
                <li>
                  <Badge tone="warning">{data.pendingApprovalPurchaseOrders}</Badge>
                  <span>Purchase orders awaiting approval (Draft)</span>
                </li>
                <li>
                  <Badge tone="info">{data.awaitingReceiptPurchaseOrders}</Badge>
                  <span>Approved orders awaiting stock receipt</span>
                </li>
                <li>
                  <Badge tone="neutral">{data.todayReceiptsCount}</Badge>
                  <span>Stock receipts recorded today</span>
                </li>
              </ul>
              <div className="inv-actions" style={{ marginTop: 14 }}>
                <Link className="btn btn-secondary btn-sm" to="/purchase-orders">Purchase Orders</Link>
                <Link className="btn btn-secondary btn-sm" to="/admin/users-settings">Settings</Link>
                <Link className="btn btn-secondary btn-sm" to="/admin/audit-logs">Audit Log</Link>
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  );
}
