import { Trash2 } from 'lucide-react';
import { Badge, Button, EmptyState, InputField } from '../../../components/ui';
import type { CartItem } from '../salesTypes';
import { formatEtb, roundMoney } from '../salesUtils';

interface SalesCartProps {
  items: CartItem[];
  cartPrescriptionRef: string;
  onCartPrescriptionRefChange: (value: string) => void;
  onUpdateQuantity: (medicineId: number, quantity: number) => void;
  onUpdateItemPrescription: (medicineId: number, ref: string) => void;
  onRemoveItem: (medicineId: number) => void;
  onClearCart: () => void;
}

export function SalesCart({
  items,
  cartPrescriptionRef,
  onCartPrescriptionRefChange,
  onUpdateQuantity,
  onUpdateItemPrescription,
  onRemoveItem,
  onClearCart,
}: SalesCartProps) {
  const hasRxItems = items.some((i) => i.medicine.isPrescriptionOnly);

  if (items.length === 0) {
    return (
      <EmptyState
        title="Cart is empty"
        description="Select medicines from the catalog to start a new counter sale."
      />
    );
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <span className="text-muted">
          <span className="mono">{items.length}</span> medicine line(s)
        </span>
        <Button variant="ghost" size="sm" onClick={onClearCart}>
          Clear Cart
        </Button>
      </div>

      <div className="sales-cart-items">
        {items.map((item) => {
          const lineTotal = roundMoney(item.medicine.sellingPrice * item.quantity);
          const needsRx = item.medicine.isPrescriptionOnly;
          const hasRxRef =
            Boolean(item.prescriptionReferenceNumber.trim()) ||
            Boolean(cartPrescriptionRef.trim());

          return (
            <div key={item.medicine.medicineId} className="sales-cart-item">
              <div className="sales-cart-item-top">
                <div>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                    <span style={{ fontWeight: 600 }}>{item.medicine.medicineName}</span>
                    {needsRx && <Badge tone="gold">Rx Only</Badge>}
                  </div>
                  <div className="sales-medicine-sub">
                    {item.medicine.strength} · {item.medicine.dosageForm} ·{' '}
                    <span className="mono">{formatEtb(item.medicine.sellingPrice)}</span>
                  </div>
                </div>
                <Button
                  variant="ghost"
                  size="sm"
                  onClick={() => onRemoveItem(item.medicine.medicineId)}
                  aria-label={`Remove ${item.medicine.medicineName}`}
                >
                  <Trash2 size={14} />
                </Button>
              </div>

              <div className="sales-cart-item-controls">
                <div className="sales-qty-stepper">
                  <button
                    type="button"
                    onClick={() => onUpdateQuantity(item.medicine.medicineId, item.quantity - 1)}
                    disabled={item.quantity <= 1}
                    aria-label="Decrease quantity"
                  >
                    −
                  </button>
                  <input
                    type="number"
                    min={1}
                    max={item.availableQuantity}
                    value={item.quantity}
                    onChange={(e) => {
                      const parsed = Number.parseInt(e.target.value, 10);
                      if (!Number.isNaN(parsed)) {
                        onUpdateQuantity(item.medicine.medicineId, parsed);
                      }
                    }}
                    aria-label={`Quantity for ${item.medicine.medicineName}`}
                  />
                  <button
                    type="button"
                    onClick={() => onUpdateQuantity(item.medicine.medicineId, item.quantity + 1)}
                    disabled={item.quantity >= item.availableQuantity}
                    aria-label="Increase quantity"
                  >
                    +
                  </button>
                </div>

                <span className="mono" style={{ fontWeight: 700 }}>
                  {formatEtb(lineTotal)}
                </span>
              </div>

              {needsRx && (
                <InputField
                  label="Item Prescription Reference #"
                  placeholder="e.g. RX-2026-001 (or enter shared ref below)"
                  value={item.prescriptionReferenceNumber}
                  onChange={(e) =>
                    onUpdateItemPrescription(item.medicine.medicineId, e.target.value)
                  }
                  error={!hasRxRef ? 'Prescription reference is required for Rx Only medicine.' : undefined}
                />
              )}
            </div>
          );
        })}
      </div>

      {hasRxItems && (
        <InputField
          label="Shared Cart Prescription Reference # (optional if set per item)"
          placeholder="Applies to all Rx Only items without an item-level reference"
          value={cartPrescriptionRef}
          onChange={(e) => onCartPrescriptionRefChange(e.target.value)}
        />
      )}
    </div>
  );
}
