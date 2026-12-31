import { useEffect, useState } from 'react';
import { ArrowLeft, Plus } from 'lucide-react';
import {
  AlertBanner, Badge, Button, ConfirmDialog, DataTable, InputField, useToast, type Column,
} from '../../components/ui';
import { useLoad } from './hooks';
import { inventoryApi } from './inventoryApi';
import type { StocktakeLine, StocktakeSummary } from './types';
import { errorMessage, formatDateTime, signed } from './utils';
import './inventory.css';

const isPosted = (status: string) => status.toLowerCase() === 'posted';

function parseCount(v: string | undefined): number | null {
  if (v === undefined || v.trim() === '') return null;
  const n = Number(v);
  return Number.isInteger(n) && n >= 0 ? n : Number.NaN;
}

function StocktakeList({ onOpen }: { onOpen: (id: number) => void }) {
  const { showToast } = useToast();
  const { data, loading, error } = useLoad(() => inventoryApi.listStocktakes(), []);
  const [creating, setCreating] = useState(false);

  async function create() {
    setCreating(true);
    try {
      const created = await inventoryApi.createStocktake();
      showToast('Stocktake started.');
      onOpen(created.stocktakeId);
    } catch (e) {
      showToast(errorMessage(e), 'error');
    } finally {
      setCreating(false);
    }
  }

  const columns: Column<StocktakeSummary>[] = [
    { key: 'id', header: '#', render: (r) => <span className="mono">{r.stocktakeId}</span> },
    { key: 'date', header: 'Started', render: (r) => formatDateTime(r.stocktakeDate) },
    { key: 'status', header: 'Status', render: (r) => <Badge tone={isPosted(r.status) ? 'success' : 'warning'}>{r.status}</Badge> },
    { key: 'prog', header: 'Counted', className: 'inv-num', render: (r) => `${r.countedLines} / ${r.totalLines}` },
    { key: 'posted', header: 'Posted at', render: (r) => (r.postedAt ? formatDateTime(r.postedAt) : '—') },
    { key: 'open', header: '', render: (r) => <Button size="sm" variant="secondary" onClick={() => onOpen(r.stocktakeId)}>Open</Button> },
  ];

  return (
    <div className="inv-page">
      <div className="inv-head">
        <p className="text-muted">Count the physical stock, compare it with the system, then post to correct the differences.</p>
        <Button onClick={() => void create()} disabled={creating}>
          <Plus size={14} /> {creating ? 'Starting…' : 'Start new stocktake'}
        </Button>
      </div>
      {error && <AlertBanner tone="danger">{error}</AlertBanner>}
      <div className="card">
        <DataTable columns={columns} rows={[...(data ?? [])].sort((a, b) => b.stocktakeId - a.stocktakeId)}
          rowKey={(r) => r.stocktakeId} loading={loading} emptyTitle="No stocktakes yet" />
      </div>
    </div>
  );
}

function StocktakeDetail({ id, onBack }: { id: number; onBack: () => void }) {
  const { showToast } = useToast();
  const { data, loading, error, reload } = useLoad(() => inventoryApi.getStocktake(id), [id]);
  const [counts, setCounts] = useState<Record<number, string>>({});
  const [filter, setFilter] = useState('');
  const [busy, setBusy] = useState(false);
  const [confirmPost, setConfirmPost] = useState(false);

  useEffect(() => {
    if (!data) return;
    const m: Record<number, string> = {};
    data.lines.forEach((l) => { m[l.stocktakeDetailId] = l.countedQuantity === null ? '' : String(l.countedQuantity); });
    setCounts(m);
  }, [data]);

  const posted = data ? isPosted(data.status) : false;
  const lines = data?.lines ?? [];
  const uncounted = lines.filter((l) => parseCount(counts[l.stocktakeDetailId]) === null).length;
  const invalid = lines.some((l) => Number.isNaN(parseCount(counts[l.stocktakeDetailId])));
  const varianceLines = lines.filter((l) => {
    const c = parseCount(counts[l.stocktakeDetailId]);
    return c !== null && !Number.isNaN(c) && c !== l.systemQuantity;
  }).length;

  async function save(): Promise<boolean> {
    if (invalid) { showToast('Counted quantities must be whole numbers, 0 or more.', 'error'); return false; }
    const payload = lines
      .map((l) => ({ stocktakeDetailId: l.stocktakeDetailId, countedQuantity: parseCount(counts[l.stocktakeDetailId]) }))
      .filter((l): l is { stocktakeDetailId: number; countedQuantity: number } => l.countedQuantity !== null);
    if (payload.length === 0) { showToast('Enter at least one count first.', 'error'); return false; }
    await inventoryApi.saveCounts(id, payload);
    return true;
  }

  async function onSave() {
    setBusy(true);
    try {
      if (await save()) { showToast('Counts saved.'); reload(); }
    } catch (e) { showToast(errorMessage(e), 'error'); } finally { setBusy(false); }
  }

  async function onPost() {
    setBusy(true);
    try {
      if (!(await save())) return;
      await inventoryApi.postStocktake(id);
      showToast('Stocktake posted. Stock has been adjusted.');
      setConfirmPost(false);
      reload();
    } catch (e) { showToast(errorMessage(e), 'error'); setConfirmPost(false); } finally { setBusy(false); }
  }

  const shown = lines.filter((l) => l.medicineName.toLowerCase().includes(filter.trim().toLowerCase()));

  const columns: Column<StocktakeLine>[] = [
    { key: 'med', header: 'Medicine', render: (r) => r.medicineName },
    { key: 'batch', header: 'Batch', render: (r) => <span className="mono">{r.batchNumber}</span> },
    { key: 'exp', header: 'Expiry', render: (r) => <span className="mono">{r.expiryDate}</span> },
    { key: 'sys', header: 'System qty', className: 'inv-num', render: (r) => r.systemQuantity },
    {
      key: 'cnt', header: 'Counted', className: 'inv-num',
      render: (r) => (
        <input
          className="field-input inv-count mono" type="number" min={0} step={1}
          disabled={posted || busy} aria-label={`Counted quantity for ${r.medicineName} ${r.batchNumber}`}
          value={counts[r.stocktakeDetailId] ?? ''}
          onChange={(e) => setCounts((c) => ({ ...c, [r.stocktakeDetailId]: e.target.value }))}
        />
      ),
    },
    {
      key: 'var', header: 'Variance', className: 'inv-num',
      render: (r) => {
        const c = parseCount(counts[r.stocktakeDetailId]);
        if (c === null || Number.isNaN(c)) return <span className="text-muted">—</span>;
        const v = c - r.systemQuantity;
        return <span style={{ color: v < 0 ? '#b42318' : v > 0 ? '#067647' : undefined }}>{v === 0 ? '0' : signed(v)}</span>;
      },
    },
  ];

  return (
    <div className="inv-page">
      <div className="inv-head">
        <Button variant="ghost" size="sm" onClick={onBack}><ArrowLeft size={14} /> All stocktakes</Button>
        {data && (
          <div className="inv-actions">
            <Badge tone={posted ? 'success' : 'warning'}>{data.status}</Badge>
            <span className="text-muted">Stocktake #{data.stocktakeId} · {formatDateTime(data.stocktakeDate)}</span>
          </div>
        )}
      </div>

      {error && <AlertBanner tone="danger">{error}</AlertBanner>}
      {loading && !data && <div className="text-muted">Loading stocktake…</div>}

      {data && (
        <div className="card">
          {posted ? (
            <AlertBanner tone="success">
              This stocktake was posted{data.postedAt ? ` on ${formatDateTime(data.postedAt)}` : ''} and is now read-only.
            </AlertBanner>
          ) : uncounted > 0 ? (
            <AlertBanner tone="warning">
              {uncounted} of {lines.length} line(s) are not counted yet. Every line must be counted before posting.
            </AlertBanner>
          ) : (
            <AlertBanner tone="info">
              All lines counted. {varianceLines} line(s) differ from the system and will be adjusted when you post.
            </AlertBanner>
          )}

          <div className="card-header" style={{ marginTop: 12 }}>
            <InputField placeholder="Filter by medicine…" value={filter} onChange={(e) => setFilter(e.target.value)} />
            {!posted && (
              <div className="inv-actions no-print">
                <Button variant="secondary" disabled={busy} onClick={() => void onSave()}>{busy ? 'Working…' : 'Save counts'}</Button>
                <Button disabled={busy || uncounted > 0 || invalid} onClick={() => setConfirmPost(true)}>Post stocktake</Button>
              </div>
            )}
          </div>

          <DataTable columns={columns} rows={shown} rowKey={(r) => r.stocktakeDetailId} emptyTitle="No lines match" />
        </div>
      )}

      <ConfirmDialog
        open={confirmPost}
        title="Post stocktake?"
        variant="primary"
        confirmLabel="Post and adjust stock"
        loading={busy}
        message={`Posting locks this stocktake and adjusts stock for ${varianceLines} line(s) with a variance. This cannot be undone.`}
        onConfirm={() => void onPost()}
        onCancel={() => setConfirmPost(false)}
      />
    </div>
  );
}

export function StocktakePage() {
  const [openId, setOpenId] = useState<number | null>(null);
  return openId === null
    ? <StocktakeList onOpen={setOpenId} />
    : <StocktakeDetail id={openId} onBack={() => setOpenId(null)} />;
}
