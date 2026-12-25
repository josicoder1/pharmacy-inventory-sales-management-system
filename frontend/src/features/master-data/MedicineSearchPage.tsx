import { useCallback, useEffect, useState } from 'react';
import { Search, XCircle } from 'lucide-react';
import { ApiError } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { AlertBanner, Badge, Button, DataTable, EmptyState, InputField, type Column } from '../../components/ui';
import { getMedicineAvailability, getMedicines } from './masterDataApi';
import { useDebouncedValue } from './useDebouncedValue';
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
        <div>
          <div style={{ fontWeight: 500 }}>{row.medicineName} <span className="text-muted">{row.strength}</span></div>
          <div className="text-muted" style={{ fontSize: 12 }}>{row.genericName} · {row.dosageForm}</div>
        </div>
      ),
    },
    { key: 'category', header: 'Category', render: (row) => row.categoryName },
    { key: 'price', header: 'Price (ETB)', render: (row) => <div className="mono" style={{ textAlign: 'right' }}>{Number(row.sellingPrice).toFixed(2)}</div> },
    {
      key: 'rx',
      header: 'Rx Flag',
      render: (row) => <Badge tone={row.isPrescriptionOnly ? 'warning' : 'neutral'}>{row.isPrescriptionOnly ? 'Prescription' : 'OTC'}</Badge>,
    },
    {
      key: 'availability',
      header: 'Availability (Total Qty)',
      render: (row) => {
        if (row.availabilityLoading) return <span className="text-muted">Checking...</span>;
        if (row.availableQuantity === null) return <span className="text-muted">Unavailable</span>;
        const inStock = row.availableQuantity > 0;
        return (
          <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <Badge tone={inStock ? 'success' : 'danger'}>{inStock ? 'In Stock' : 'Out of Stock'}</Badge>
            <span className="mono" style={{ fontSize: 12 }}>{row.availableQuantity}</span>
          </div>
        );
      },
    },
  ];

  const showEmptySearch = !loading && !error && rows.length === 0;

  return (
    <div style={{ display: 'grid', gap: 16 }}>
      {isCashier && (
        <AlertBanner tone="info" title="Total quantity only">
          You can search medicines and see total available quantity for billing. Batch number, expiry date, and cost price are restricted for cashier role.
        </AlertBanner>
      )}
      {error && <AlertBanner tone="danger" title="Medicine search issue">{error}</AlertBanner>}

      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 16, marginBottom: 16, flexWrap: 'wrap' }}>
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

        <div style={{ marginBottom: 16, maxWidth: 460 }}>
          <InputField
            label="Search medicines"
            placeholder="e.g. Amoxicillin 500 mg"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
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
          <DataTable
            columns={columns}
            rows={rows}
            rowKey={(row) => row.medicineId}
            loading={loading}
            emptyTitle="No medicines found"
            emptyDescription="Try a different search."
          />
        )}

        <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12, marginTop: 12, flexWrap: 'wrap' }}>
          <p className="text-muted" style={{ fontSize: 12, margin: 0 }}>
            <Search size={12} style={{ verticalAlign: 'middle' }} /> Showing total available quantity only{isCashier ? ' (cashier view)' : ''}. No batch number, expiry date, or cost price is displayed.
          </p>
          {!loading && <span className="text-muted" style={{ fontSize: 12 }}>{rows.length} result{rows.length === 1 ? '' : 's'}</span>}
        </div>
      </div>
    </div>
  );
}
