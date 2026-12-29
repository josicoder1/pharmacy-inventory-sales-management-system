import { useEffect, useState } from 'react';
import { ApiError } from '../../api/client';
import { AlertBanner, Badge, DataTable, Modal, type Column } from '../../components/ui';
import { getMedicineAvailability } from './masterDataApi';
import type { BatchAvailabilityResponse, MedicineAvailabilityResponse, MedicineResponse } from './types';
import styles from './MasterData.module.css';

interface Props {
  open: boolean;
  medicine: MedicineResponse | null;
  /** Admin/Pharmacist can see batch breakdown; Cashier must see total qty only. */
  canSeeBatches: boolean;
  onClose: () => void;
}

function formatDate(value: string) {
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return value;
  return d.toLocaleDateString();
}

export function MedicineAvailabilityDrawer({ open, medicine, canSeeBatches, onClose }: Props) {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<MedicineAvailabilityResponse | null>(null);

  useEffect(() => {
    if (!open || !medicine) return;
    let cancelled = false;
    setLoading(true);
    setError(null);
    setData(null);
    (async () => {
      try {
        const res = await getMedicineAvailability(medicine.medicineId);
        if (!cancelled) setData(res);
      } catch (err) {
        if (!cancelled) setError(err instanceof ApiError ? err.message : 'Failed to load availability.');
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [open, medicine]);

  const batchColumns: Column<BatchAvailabilityResponse>[] = [
    { key: 'batch', header: 'Batch #', render: (row) => <span className="mono">{row.batchNumber}</span> },
    { key: 'expiry', header: 'Expiry Date', render: (row) => <span className="mono">{formatDate(row.expiryDate)}</span> },
    { key: 'qty', header: 'Remaining Qty', render: (row) => <div className="mono" style={{ textAlign: 'right' }}>{row.remainingQuantity}</div> },
  ];

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={medicine ? `Availability · ${medicine.medicineName} ${medicine.strength}` : 'Availability'}
      size="lg"
    >
      <div className={styles.stack}>
        {error && <AlertBanner tone="danger">{error}</AlertBanner>}

        <div className="card" style={{ padding: 16 }}>
          <div className={styles.availabilityTotal}>
            <div>
              <div className="text-muted" style={{ fontSize: 12, marginBottom: 4 }}>Total available quantity</div>
              <div style={{ fontSize: 28, fontWeight: 700 }} className="mono">
                {loading ? '…' : data?.availableQuantity ?? 0}
              </div>
            </div>
            <div style={{ display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
              {medicine && (
                <Badge tone={medicine.isPrescriptionOnly ? 'warning' : 'neutral'}>
                  {medicine.isPrescriptionOnly ? 'Prescription' : 'OTC'}
                </Badge>
              )}
              {data && (
                <Badge tone={data.availableQuantity > 0 ? 'success' : 'danger'}>
                  {data.availableQuantity > 0 ? 'In Stock' : 'Out of Stock'}
                </Badge>
              )}
            </div>
          </div>
        </div>

        {canSeeBatches ? (
          <div>
            <h3 className="card-title" style={{ marginBottom: 8 }}>Batch breakdown</h3>
            <p className="text-muted" style={{ fontSize: 12, marginBottom: 12 }}>
              Batch details are visible to Admin/Pharmacist only. Cost price is not shown here.
            </p>
            <DataTable
              columns={batchColumns}
              rows={data?.batches ?? []}
              rowKey={(row) => row.batchId}
              loading={loading}
              emptyTitle="No available batches"
              emptyDescription="There are no non-expired batches with remaining quantity for this medicine."
            />
          </div>
        ) : (
          <AlertBanner tone="info" title="Batch details restricted">
            Only total available quantity is shown for your role. Batch number, expiry date, and cost are hidden.
          </AlertBanner>
        )}
      </div>
    </Modal>
  );
}
