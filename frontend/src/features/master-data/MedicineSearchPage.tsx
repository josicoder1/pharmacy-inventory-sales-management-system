import { useCallback, useEffect, useState } from 'react';
import { Search, XCircle } from 'lucide-react';
import { ApiError } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { AlertBanner, Badge, Button, DataTable, EmptyState, InputField, type Column } from '../../components/ui';
import { getMedicineAvailability, getMedicines } from './masterDataApi';
import { useDebouncedValue } from './useDebouncedValue';
import styles from './MasterData.module.css';
import type { MedicineResponse } from './types';

interface MedicineRow extends MedicineResponse {
  availableQuantity: number | null;
  availabilityLoading: boolean;
}

export function MedicineSearchPage() {
  const { session } = useAuth();
  const isCashier = session?.role === 'Cashier';

  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [rows, setRows] = useState<MedicineRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async (q: string) => {
    setLoading(true);
    setError(null);
    try {
      const meds = await getMedicines(q || undefined);
      const base: MedicineRow[] = meds.map((m) => ({ ...m, availableQuantity: null, availabilityLoading: true }));
      setRows(base);

      // fetch availability totals (safe for all roles; UI only shows total)
      const results = await Promise.allSettled(meds.map((m) => getMedicineAvailability(m.medicineId)));
      setRows((prev) => prev.map((row, idx) => {
        const r = results[idx];
        if (r.status === 'fulfilled') {
          return { ...row, availableQuantity: r.value.availableQuantity, availabilityLoading: false };
        }
        return { ...row, availableQuantity: null, availabilityLoading: false };
      }));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load medicines.');
      setRows([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load(search);
  }, [load, search]);

  const debouncedSearch = useDebouncedValue(searchInput, 350);

  useEffect(() => {
    setSearch(debouncedSearch.trim());
  }, [debouncedSearch]);

  const columns: Column<MedicineRow>[] = [
    {
      key: 'medicine',
      header: 'Medicine',
      render: (row) => (
        <div className={styles.medCell}>
          <div className={styles.medTitleRow}>
            <span className={styles.medName}>{row.medicineName}</span>
            <span className={styles.medStrength}>{row.strength}</span>
          </div>
          <div className={styles.medSub}>
            {row.genericName} · {row.dosageForm}
          </div>
        </div>
      ),
    },
    {
      key: 'category',
      header: 'Category',
      render: (row) => <span className={styles.categoryChip}>{row.categoryName}</span>,
    },
    {
      key: 'price',
      header: 'Price (ETB)',
      className: 'num-col',
      render: (row) => (
        <span className={`mono ${styles.priceValue}`}>
          {Number(row.sellingPrice).toFixed(2)}
        </span>
      ),
    },
    {
      key: 'rx',
      header: 'Type',
      className: styles.centerCol,
      render: (row) => (
        <Badge tone={row.isPrescriptionOnly ? 'warning' : 'neutral'}>
          {row.isPrescriptionOnly ? 'Rx Only' : 'OTC'}
        </Badge>
      ),
    },
    {
      key: 'availability',
      header: 'Availability (Total Qty)',
      className: 'num-col',
      render: (row) => {
        if (row.availabilityLoading) return <span className="text-muted">Checking…</span>;
        if (row.availableQuantity === null) return <span className="text-muted">Unavailable</span>;
        const qty = row.availableQuantity;
        const tone = qty <= 0 ? 'danger' : qty <= row.reorderLevel ? 'warning' : 'success';
        const label = qty <= 0 ? 'Out of Stock' : qty <= row.reorderLevel ? 'Low Stock' : 'In Stock';
        return (
          <div className={styles.availabilityCell}>
            <Badge tone={tone}>{label}</Badge>
            <span className={`mono ${styles.qtyPill}`}>{qty}</span>
          </div>
        );
      },
    },
  ];

  const showEmptySearch = !loading && !error && rows.length === 0;

  return (
    <div className={styles.stack}>
      {isCashier && (
        <AlertBanner tone="info" title="Total quantity only">
          You can search medicines and see total available quantity for billing. Batch number, expiry date, and cost price are restricted for cashier role.
        </AlertBanner>
      )}
      {error && <AlertBanner tone="danger" title="Medicine search issue">{error}</AlertBanner>}

      <div className="card">
        <div className={styles.headerRow}>
          <div>
            <h2 className="section-title">Medicine Availability Lookup</h2>
            <p className="text-muted" style={{ marginTop: 4 }}>
              Search by medicine name, generic name, strength, or dosage form.
            </p>
          </div>
          {searchInput && (
            <Button variant="secondary" onClick={() => { setSearchInput(''); setSearch(''); }}>
              <XCircle size={16} /> Clear Search
            </Button>
          )}
        </div>

        <div className={styles.searchWrapWide}>
          <InputField
            label="Search medicines"
            type="search"
            placeholder="e.g. Amoxicillin 500 mg"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            aria-label="Search medicines by name, generic name, strength, or dosage form"
          />
        </div>

        {showEmptySearch ? (
          <div className="table-wrap">
            <EmptyState
              title={search ? `No medicines found for "${search}"` : 'No medicines found'}
              description={search ? 'Try a different medicine name, generic name, strength, or dosage form.' : 'No medicines are available in the catalog yet.'}
            />
            {search && (
              <div style={{ display: 'flex', justifyContent: 'center', paddingBottom: 20 }}>
                <Button variant="secondary" size="sm" onClick={() => { setSearchInput(''); setSearch(''); }}>
                  Clear Search
                </Button>
              </div>
            )}
          </div>
        ) : (
          <div className={styles.sharpTable}>
            <DataTable
              columns={columns}
              rows={rows}
              rowKey={(row) => row.medicineId}
              loading={loading}
              emptyTitle="No medicines found"
              emptyDescription="Try a different search."
            />
          </div>
        )}

        <div className={styles.tableMeta}>
          <p className="text-muted" style={{ fontSize: 12, margin: 0 }}>
            <Search size={12} style={{ verticalAlign: 'middle' }} /> Showing total available quantity only{isCashier ? ' (cashier view)' : ''}. No batch number, expiry date, or cost price is displayed.
          </p>
          {!loading && <span className="text-muted" style={{ fontSize: 12 }}>{rows.length} result{rows.length === 1 ? '' : 's'}</span>}
        </div>
      </div>
    </div>
  );
}
