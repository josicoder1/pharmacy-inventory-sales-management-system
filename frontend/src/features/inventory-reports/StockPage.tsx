import { useEffect, useState } from 'react';
import { Plus } from 'lucide-react';
import {
  AlertBanner, Badge, Button, DataTable, InputField, Modal, SelectField, TextAreaField, useToast,
  type BadgeTone, type Column,
} from '../../components/ui';
import { useLoad } from './hooks';
import { inventoryApi } from './inventoryApi';
import { stockApi, type MedicineAvailability, type MedicineLite } from './stockApi';
import type { AdjustmentType, ExpiryAlert, StockAdjustment, StockMovementLine } from './types';
import { errorMessage, formatDateTime, signed } from './utils';
import './inventory.css';

interface BatchRow { batchId: number; batchNumber: string; expiryDate: string; remainingQuantity: number; status: string }

function mergeBatches(av: MedicineAvailability | null, exp: ExpiryAlert | null, medicineId: number): BatchRow[] {
  const map = new Map<number, BatchRow>();
  av?.batches?.forEach((b) => map.set(b.batchId, { ...b, status: 'OK' }));
  exp?.items.filter((i) => i.medicineId === medicineId).forEach((i) =>
    map.set(i.batchId, {
      batchId: i.batchId, batchNumber: i.batchNumber, expiryDate: i.expiryDate,
      remainingQuantity: i.remainingQuantity, status: i.status,
    }));
  return [...map.values()].sort((a, b) => a.expiryDate.localeCompare(b.expiryDate));
}

const movementTone: Record<string, BadgeTone> = {
  Received: 'success', Sold: 'info', Adjusted: 'warning', Cancelled: 'neutral', Returned: 'gold',
};

const batchColumns: Column<BatchRow>[] = [
  { key: 'batch', header: 'Batch', render: (r) => <span className="mono">{r.batchNumber}</span> },
  { key: 'exp', header: 'Expiry date', render: (r) => <span className="mono">{r.expiryDate}</span> },
  { key: 'qty', header: 'Remaining', className: 'inv-num', render: (r) => r.remainingQuantity },
  {
    key: 'status', header: 'Status',
    render: (r) => (
      <Badge tone={r.status === 'Expired' ? 'danger' : r.status === 'Near expiry' ? 'warning' : 'success'}>
        {r.status === 'OK' ? 'In date' : r.status}
      </Badge>
    ),
  },
];

const movementColumns: Column<StockMovementLine>[] = [
  { key: 'date', header: 'Date', render: (r) => formatDateTime(r.movementDate) },
  { key: 'label', header: 'Type', render: (r) => <Badge tone={movementTone[r.label] ?? 'neutral'}>{r.label}</Badge> },
  { key: 'batch', header: 'Batch', render: (r) => <span className="mono">{r.batchNumber}</span> },
  {
    key: 'qty', header: 'Qty change', className: 'inv-num',
    render: (r) => <span style={{ color: r.quantityChange < 0 ? '#b42318' : '#067647' }}>{signed(r.quantityChange)}</span>,
  },
  { key: 'user', header: 'By', render: (r) => r.username ?? '—' },
  { key: 'notes', header: 'Notes', render: (r) => r.notes ?? '' },
];

const historyColumns: Column<StockAdjustment>[] = [
  { key: 'id', header: '#', render: (r) => <span className="mono">{r.adjustmentId}</span> },
  { key: 'date', header: 'Date', render: (r) => formatDateTime(r.adjustmentDate) },
  { key: 'type', header: 'Type', render: (r) => <Badge tone={r.adjustmentType === 'Stocktake' ? 'info' : 'warning'}>{r.adjustmentType}</Badge> },
  { key: 'reason', header: 'Reason', render: (r) => r.reason },
  { key: 'by', header: 'By', render: (r) => r.performedByName },
  {
    key: 'lines', header: 'Batches',
    render: (r) => r.details.map((d) => `${d.batchNumber} (${signed(d.quantityChange)})`).join(', '),
  },
];

function AdjustModal({ medicine, batches, onClose, onDone }: {
  medicine: MedicineLite; batches: BatchRow[]; onClose: () => void; onDone: () => void;
}) {
  const { showToast } = useToast();
  const [type, setType] = useState<AdjustmentType>('Damage');
  const [batchId, setBatchId] = useState('');
  const [qty, setQty] = useState('');
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const isCorrection = type === 'Correction';
  const batch = batches.find((b) => String(b.batchId) === batchId);

  async function submit() {
    setError(null);
    const n = Number(qty);
    if (!batch) return setError('Select a batch.');
    if (!Number.isInteger(n) || n === 0) return setError('Enter a whole number other than zero.');
    if (!isCorrection && n < 0) return setError('Enter a positive quantity to remove.');
    const change = isCorrection ? n : -n;
    if (change < 0 && -change > batch.remainingQuantity) {
      return setError(`Only ${batch.remainingQuantity} unit(s) remain in this batch.`);
    }
    if (!reason.trim()) return setError('A reason is required.');
    setSaving(true);
    try {
      await inventoryApi.createAdjustment({
        adjustmentType: type, reason: reason.trim(), details: [{ batchId: batch.batchId, quantityChange: change }],
      });
      showToast('Stock adjustment saved.');
      onDone();
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setSaving(false);
    }
  }

  return (
    <Modal
      open
      title={`Adjust stock — ${medicine.medicineName}`}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={saving}>Cancel</Button>
          <Button onClick={() => void submit()} disabled={saving}>{saving ? 'Saving…' : 'Save adjustment'}</Button>
        </>
      }
    >
      <div className="form-stack">
        {error && <AlertBanner tone="danger">{error}</AlertBanner>}
        <SelectField label="Adjustment type" value={type} onChange={(e) => setType(e.target.value as AdjustmentType)}>
          <option value="Damage">Damage (write-off)</option>
          <option value="Expiry">Expiry (write-off)</option>
          <option value="Loss">Loss (write-off)</option>
          <option value="Correction">Correction (add or remove)</option>
        </SelectField>
        <SelectField label="Batch" value={batchId} onChange={(e) => setBatchId(e.target.value)}>
          <option value="">Select a batch…</option>
          {batches.map((b) => (
            <option key={b.batchId} value={b.batchId}>
              {b.batchNumber} — exp {b.expiryDate} — {b.remainingQuantity} left{b.status !== 'OK' ? ` (${b.status})` : ''}
            </option>
          ))}
        </SelectField>
        <InputField
          label={isCorrection ? 'Quantity change (+ adds, − removes)' : 'Quantity to remove'}
          type="number" step={1} value={qty} onChange={(e) => setQty(e.target.value)}
          helperText={batch ? `Batch currently holds ${batch.remainingQuantity}.` : undefined}
        />
        <TextAreaField label="Reason (required)" rows={3} maxLength={250} value={reason}
          onChange={(e) => setReason(e.target.value)} />
      </div>
    </Modal>
  );
}

function AdjustmentHistory() {
  const { data, loading, error } = useLoad(() => inventoryApi.getAdjustments(), []);
  const rows = [...(data ?? [])].sort((a, b) => b.adjustmentId - a.adjustmentId);
  return (
    <div className="card">
      {error && <AlertBanner tone="danger">{error}</AlertBanner>}
      <DataTable columns={historyColumns} rows={rows} rowKey={(r) => r.adjustmentId} loading={loading}
        emptyTitle="No stock adjustments yet" />
    </div>
  );
}

function MedicineStock() {
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<MedicineLite[]>([]);
  const [searching, setSearching] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);
  const [selected, setSelected] = useState<MedicineLite | null>(null);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [tab, setTab] = useState<'batches' | 'movements'>('batches');
  const [adjusting, setAdjusting] = useState(false);

  useEffect(() => {
    let alive = true;
    const h = window.setTimeout(() => {
      setSearching(true);
      setSearchError(null);
      stockApi.searchMedicines(query)
        .then((r) => { if (alive) setResults(r.filter((m) => m.isActive)); })
        .catch((e) => { if (alive) setSearchError(errorMessage(e)); })
        .finally(() => { if (alive) setSearching(false); });
    }, 300);
    return () => { alive = false; window.clearTimeout(h); };
  }, [query]);

  const detail = useLoad(async () => {
    if (!selected) return null;
    const [av, exp] = await Promise.all([stockApi.getAvailability(selected.medicineId), inventoryApi.getExpiry()]);
    return { av, exp };
  }, [selected?.medicineId]);

  const mov = useLoad(async () => {
    if (!selected) return null;
    return inventoryApi.getMovements(selected.medicineId, from || undefined, to || undefined);
  }, [selected?.medicineId, from, to]);

  const batches = selected && detail.data ? mergeBatches(detail.data.av, detail.data.exp, selected.medicineId) : [];

  const pickColumns: Column<MedicineLite>[] = [
    { key: 'name', header: 'Medicine', render: (r) => <strong>{r.medicineName}</strong> },
    { key: 'gen', header: 'Generic', render: (r) => r.genericName },
    { key: 'str', header: 'Strength / form', render: (r) => `${r.strength} ${r.dosageForm}` },
    { key: 'cat', header: 'Category', render: (r) => r.categoryName },
    {
      key: 'act', header: '',
      render: (r) => (
        <Button size="sm" variant={selected?.medicineId === r.medicineId ? 'primary' : 'secondary'} onClick={() => setSelected(r)}>
          {selected?.medicineId === r.medicineId ? 'Selected' : 'Select'}
        </Button>
      ),
    },
  ];

  return (
    <div className="inv-page">
      <div className="card">
        <InputField label="Find a medicine" placeholder="Search by name…" value={query}
          onChange={(e) => setQuery(e.target.value)} />
        {searchError && <AlertBanner tone="danger">{searchError}</AlertBanner>}
        <div className="inv-scroll" style={{ marginTop: 12 }}>
          <DataTable columns={pickColumns} rows={results} rowKey={(r) => r.medicineId} loading={searching}
            emptyTitle="No medicines found" />
        </div>
      </div>

      {selected && (
        <div className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">{selected.medicineName} {selected.strength}</h2>
              <p className="text-muted">
                Available (in date): <strong className="mono">{detail.data?.av.availableQuantity ?? '…'}</strong>
                {' · '}Reorder level: <span className="mono">{selected.reorderLevel}</span>
                {mov.data && <> {' · '}Total on hand: <span className="mono">{mov.data.currentStock}</span></>}
              </p>
            </div>
            <Button size="sm" onClick={() => setAdjusting(true)} disabled={detail.loading}>
              <Plus size={14} /> Adjust / Write-off
            </Button>
          </div>

          {(detail.error || mov.error) && <AlertBanner tone="danger">{detail.error ?? mov.error}</AlertBanner>}

          <div className="inv-actions" style={{ marginBottom: 12 }}>
            <Button size="sm" variant={tab === 'batches' ? 'primary' : 'secondary'} onClick={() => setTab('batches')}>Batches</Button>
            <Button size="sm" variant={tab === 'movements' ? 'primary' : 'secondary'} onClick={() => setTab('movements')}>Movement history</Button>
          </div>

          {tab === 'batches' ? (
            <DataTable columns={batchColumns} rows={batches} rowKey={(r) => r.batchId} loading={detail.loading}
              emptyTitle="No batches with stock" />
          ) : (
            <>
              <div className="inv-grid-3" style={{ marginBottom: 12 }}>
                <InputField label="From date" type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
                <InputField label="To date" type="date" value={to} onChange={(e) => setTo(e.target.value)} />
                <div style={{ alignSelf: 'end' }}>
                  <Button size="sm" variant="ghost" onClick={() => { setFrom(''); setTo(''); }}>Clear dates</Button>
                </div>
              </div>
              <DataTable columns={movementColumns} rows={mov.data?.movements ?? []} rowKey={(r) => r.movementId}
                loading={mov.loading} emptyTitle="No movements in this period" />
            </>
          )}
        </div>
      )}

      {adjusting && selected && (
        <AdjustModal
          medicine={selected}
          batches={batches}
          onClose={() => setAdjusting(false)}
          onDone={() => { setAdjusting(false); detail.reload(); mov.reload(); }}
        />
      )}
    </div>
  );
}

export function StockPage() {
  const [tab, setTab] = useState<'stock' | 'history'>('stock');
  return (
    <div className="inv-page">
      <div className="inv-actions">
        <Button variant={tab === 'stock' ? 'primary' : 'secondary'} size="sm" onClick={() => setTab('stock')}>Medicine stock</Button>
        <Button variant={tab === 'history' ? 'primary' : 'secondary'} size="sm" onClick={() => setTab('history')}>Adjustment history</Button>
      </div>
      {tab === 'stock' ? <MedicineStock /> : <AdjustmentHistory />}
    </div>
  );
}
