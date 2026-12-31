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
  return d.toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
}

function daysUntil(value: string): number | null {
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return null;
  const now = new Date();
  now.setHours(0, 0, 0, 0);
  d.setHours(0, 0, 0, 0);
  return Math.round((d.getTime() - now.getTime()) / (1000 * 60 * 60 * 24));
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
    {
      key: 'batch',
      header: 'Batch #',
      render: (row) => <span className={`mono ${styles.batchNo}`}>{row.batchNumber}</span>,
    },
    {
      key: 'expiry',
      header: 'Expiry Date',
      render: (row) => <span className="mono">{formatDate(row.expiryDate)}</span>,
    },
    {
      key: 'status',
      header: 'Expiry Status',
      className: styles.centerCol,
      render: (row) => {
        const days = daysUntil(row.expiryDate);
        if (days !== null && days < 0) return <Badge tone="danger">Expired</Badge>;
        if (days !== null && days <= 90) return <Badge tone="warning">Near Expiry ({days}d)</Badge>;
        return <Badge tone="success">In Date</Badge>;
      },
    },
    {
      key: 'qty',
      header: 'Remaining Qty',
      className: 'num-col',
      render: (row) => <span className={`mono ${styles.qtyPill}`}>{row.remainingQuantity}</span>,
    },
  ];

  const qty = data?.availableQuantity ?? 0;
  const stockTone = qty <= 0 ? 'danger' : medicine && qty <= medicine.reorderLevel ? 'warning' : 'success';
  const stockLabel = qty <= 0 ? 'Out of Stock' : medicine && qty <= medicine.reorderLevel ? 'Low Stock' : 'In Stock';

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={medicine ? `${medicine.medicineName} · Details` : 'Medicine Details'}
      size="lg"
    >
      <div className={styles.stack}>
        {error && <AlertBanner tone="danger">{error}</AlertBanner>}

        <div className={styles.detailHero}>
          <div className={styles.detailAccent} />
          <div className={styles.detailHeroBody}>
            <div className={styles.detailHeroLeft}>
              {medicine && (
                <>
                  <div className={styles.medTitleRow}>
                    <span className={styles.detailMedTitle}>{medicine.medicineName}</span>
                    <span className={styles.medStrength}>{medicine.strength}</span>
                    <Badge tone={medicine.isPrescriptionOnly ? 'warning' : 'neutral'}>
                      {medicine.isPrescriptionOnly ? 'Rx Only' : 'OTC'}
                    </Badge>
                    {data && <Badge tone={stockTone}>{stockLabel}</Badge>}
                  </div>
                  <div className={styles.medSub}>
                    {medicine.genericName} · {medicine.dosageForm} · {medicine.unit}
                  </div>
                  <div className={styles.detailMetaRow}>
                    <span className={styles.categoryChip}>{medicine.categoryName}</span>
                    <span className={styles.detailStatChip}>
                      Price: <strong className="mono">{Number(medicine.sellingPrice).toFixed(2)} ETB</strong>
                    </span>
                    <span className={styles.detailStatChip}>
                      Reorder: <strong className="mono">{medicine.reorderLevel}</strong>
                    </span>
                  </div>
                </>
              )}
            </div>

            <div className={styles.detailQtyBox}>
              <div className={styles.detailLabel}>Available Qty</div>
              <div className={`mono ${styles.detailQtyValue}`}>
                {loading ? '…' : qty}
              </div>
            </div>
          </div>
        </div>

        {canSeeBatches ? (
          <div>
            <div className={styles.detailSectionHead}>
              <h3 className="card-title">Batch Breakdown</h3>
              <span className="text-muted" style={{ fontSize: 12 }}>
                {(data?.batches ?? []).length} active batch{(data?.batches ?? []).length === 1 ? '' : 'es'} · Cost price hidden
              </span>
            </div>
            <div className={styles.sharpTable}>
              <DataTable
                columns={batchColumns}
                rows={data?.batches ?? []}
                rowKey={(row) => row.batchId}
                loading={loading}
                emptyTitle="No available batches"
                emptyDescription="There are no non-expired batches with remaining quantity for this medicine."
              />
            </div>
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
