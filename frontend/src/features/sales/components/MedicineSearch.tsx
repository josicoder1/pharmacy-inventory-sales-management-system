import { useEffect, useState } from 'react';
import { Plus, Search } from 'lucide-react';
import { ApiError } from '../../../api/client';
import { AlertBanner, Badge, Button, EmptyState, InputField } from '../../../components/ui';
import { salesApi } from '../salesApi';
import type { MedicineCatalogItem } from '../salesTypes';
import { formatEtb } from '../salesUtils';

interface MedicineSearchProps {
  cartQuantities: Record<number, number>;
  onAddMedicine: (medicine: MedicineCatalogItem, availableQuantity: number) => void;
}

export function MedicineSearch({ cartQuantities, onAddMedicine }: MedicineSearchProps) {
  const [searchTerm, setSearchTerm] = useState('');
  const [medicines, setMedicines] = useState<MedicineCatalogItem[]>([]);
  const [availabilityMap, setAvailabilityMap] = useState<Record<number, number>>({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    const timer = window.setTimeout(async () => {
      setLoading(true);
      setError(null);
      try {
        const list = await salesApi.searchMedicines(searchTerm);
        if (!active) return;
        const activeOnly = list.filter((m) => m.isActive);
        setMedicines(activeOnly);

        const entries = await Promise.all(
          activeOnly.slice(0, 30).map(async (m) => {
            try {
              const av = await salesApi.getMedicineAvailability(m.medicineId);
              return [m.medicineId, av.availableQuantity] as const;
            } catch {
              return [m.medicineId, 0] as const;
            }
          }),
        );
        if (!active) return;
        setAvailabilityMap((prev) => {
          const next = { ...prev };
          for (const [id, qty] of entries) {
            next[id] = qty;
          }
          return next;
        });
      } catch (err) {
        if (!active) return;
        setError(err instanceof ApiError ? err.message : 'Unable to load medicines catalog.');
      } finally {
        if (active) setLoading(false);
      }
    }, 250);

    return () => {
      active = false;
      window.clearTimeout(timer);
    };
  }, [searchTerm]);

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="section-title">Medicine Catalog</h2>
          <p className="text-muted">Search active medicines and add available items to the cart.</p>
        </div>
      </div>

      <div className="sales-catalog-search">
        <div style={{ flex: 1 }}>
          <InputField
            label="Search Medicines"
            placeholder="Search by brand or generic name..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
          />
        </div>
        {searchTerm && (
          <Button variant="secondary" onClick={() => setSearchTerm('')}>
            Clear
          </Button>
        )}
      </div>

      {error && (
        <div style={{ marginBottom: 12 }}>
          <AlertBanner tone="danger" title="Catalog Error">
            {error}
          </AlertBanner>
        </div>
      )}

      {loading ? (
        <div className="empty-state">
          <Search size={20} className="text-muted" />
          <p className="text-muted">Searching medicines...</p>
        </div>
      ) : medicines.length === 0 ? (
        <EmptyState
          title="No matching medicines"
          description="Try a different brand name, generic name, or clear the search filter."
        />
      ) : (
        <div className="sales-catalog-list">
          {medicines.map((med) => {
            const available = availabilityMap[med.medicineId] ?? 0;
            const inCart = cartQuantities[med.medicineId] ?? 0;
            const remainingToAdd = Math.max(0, available - inCart);
            const isOutOfStock = available <= 0;

            return (
              <div
                key={med.medicineId}
                className={`sales-medicine-card ${isOutOfStock ? 'sales-medicine-card-disabled' : ''}`}
              >
                <div className="sales-medicine-meta">
                  <div className="sales-medicine-title-row">
                    <span className="sales-medicine-name">{med.medicineName}</span>
                    {isOutOfStock ? (
                      <Badge tone="danger">Out of Stock</Badge>
                    ) : med.isPrescriptionOnly ? (
                      <Badge tone="gold">Rx Only</Badge>
                    ) : (
                      <Badge tone="neutral">OTC</Badge>
                    )}
                  </div>
                  <span className="sales-medicine-sub">
                    {med.genericName} · {med.strength} · {med.dosageForm} ({med.unit})
                  </span>
                  <span className="sales-medicine-sub">
                    Available:{' '}
                    <span className="mono">{available}</span>
                    {inCart > 0 && (
                      <>
                        {' '}
                        · In cart: <span className="mono">{inCart}</span>
                      </>
                    )}
                  </span>
                </div>

                <div className="sales-medicine-actions">
                  <div className="sales-medicine-price">
                    <div className="mono" style={{ fontWeight: 700, fontSize: 13.5 }}>
                      {formatEtb(med.sellingPrice)}
                    </div>
                    <div className="sales-medicine-sub">per {med.unit}</div>
                  </div>
                  <Button
                    size="sm"
                    variant={isOutOfStock ? 'secondary' : 'primary'}
                    disabled={isOutOfStock || remainingToAdd <= 0}
                    onClick={() => onAddMedicine(med, available)}
                  >
                    <Plus size={14} />
                    {isOutOfStock ? 'Unavailable' : remainingToAdd <= 0 ? 'Max Added' : 'Add'}
                  </Button>
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
