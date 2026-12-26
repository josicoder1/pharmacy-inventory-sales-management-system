import { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { ShoppingCart } from 'lucide-react';
import { ApiError } from '../../../api/client';
import { AlertBanner, Button, InputField, TextAreaField, useToast } from '../../../components/ui';
import { useAuth } from '../../../context/AuthContext';
import type { SystemSettingsResponse } from '../../../types/admin';
import { DiscountApprovalModal } from '../components/DiscountApprovalModal';
import { MedicineSearch } from '../components/MedicineSearch';
import { PaymentSection } from '../components/PaymentSection';
import { SalesCart } from '../components/SalesCart';
import { salesApi } from '../salesApi';
import type { CartItem, CreateSaleRequest, MedicineCatalogItem, PaymentMethod } from '../salesTypes';
import { calculateSaleTotals, formatEtb } from '../salesUtils';
import '../sales.css';

export function PosPage() {
  const navigate = useNavigate();
  const { session } = useAuth();
  const { showToast } = useToast();

  const [settings, setSettings] = useState<SystemSettingsResponse | null>(null);
  const [settingsError, setSettingsError] = useState<string | null>(null);

  const [cart, setCart] = useState<CartItem[]>([]);
  const [cartPrescriptionRef, setCartPrescriptionRef] = useState('');
  const [discountPercentInput, setDiscountPercentInput] = useState('0');
  const [discountReason, setDiscountReason] = useState('');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [amountReceived, setAmountReceived] = useState('0');
  const [paymentReference, setPaymentReference] = useState('');

  const [mobileTab, setMobileTab] = useState<'catalog' | 'cart'>('catalog');
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);

  const [approvalModalOpen, setApprovalModalOpen] = useState(false);
  const [approvalError, setApprovalError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const s = await salesApi.getSettings();
        if (active) setSettings(s);
      } catch (err) {
        if (active) {
          setSettingsError(
            err instanceof ApiError ? err.message : 'Unable to load pharmacy tax & discount settings.',
          );
        }
      }
    })();
    return () => {
      active = false;
    };
  }, []);

  const vatRate = settings?.vatRate ?? 15;
  const maxCashierDiscount = settings?.maxCashierDiscount ?? 5;
  const isCashier = session?.role === 'Cashier';

  const parsedDiscount = Number.parseFloat(discountPercentInput);
  const discountPercent = Number.isNaN(parsedDiscount) ? 0 : parsedDiscount;

  const rawSubtotal = useMemo(
    () => cart.reduce((sum, item) => sum + item.medicine.sellingPrice * item.quantity, 0),
    [cart],
  );

  const totals = useMemo(
    () => calculateSaleTotals(rawSubtotal, discountPercent, vatRate),
    [rawSubtotal, discountPercent, vatRate],
  );

  useEffect(() => {
    if (paymentMethod !== 'Cash') {
      setAmountReceived(totals.grandTotal.toFixed(2));
    }
  }, [paymentMethod, totals.grandTotal]);

  const cartQuantities = useMemo(() => {
    const map: Record<number, number> = {};
    for (const item of cart) {
      map[item.medicine.medicineId] = item.quantity;
    }
    return map;
  }, [cart]);

  const handleAddMedicine = (medicine: MedicineCatalogItem, availableQuantity: number) => {
    setSubmitError(null);
    setCart((prev) => {
      const existing = prev.find((i) => i.medicine.medicineId === medicine.medicineId);
      if (existing) {
        if (existing.quantity >= availableQuantity) return prev;
        return prev.map((i) =>
          i.medicine.medicineId === medicine.medicineId
            ? { ...i, availableQuantity, quantity: i.quantity + 1 }
            : i,
        );
      }
      return [
        ...prev,
        {
          medicine,
          availableQuantity,
          quantity: 1,
          prescriptionReferenceNumber: '',
        },
      ];
    });
  };

  const handleUpdateQuantity = (medicineId: number, nextQty: number) => {
    setCart((prev) =>
      prev.map((i) => {
        if (i.medicine.medicineId !== medicineId) return i;
        const clamped = Math.max(1, Math.min(i.availableQuantity, nextQty));
        return { ...i, quantity: clamped };
      }),
    );
  };

  const handleUpdateItemPrescription = (medicineId: number, ref: string) => {
    setCart((prev) =>
      prev.map((i) =>
        i.medicine.medicineId === medicineId ? { ...i, prescriptionReferenceNumber: ref } : i,
      ),
    );
  };

  const handleRemoveItem = (medicineId: number) => {
    setCart((prev) => prev.filter((i) => i.medicine.medicineId !== medicineId));
  };

  const handleClearCart = () => {
    setCart([]);
    setCartPrescriptionRef('');
    setDiscountPercentInput('0');
    setDiscountReason('');
    setAmountReceived('0');
    setPaymentReference('');
    setSubmitError(null);
  };

  const exceedsCashierLimit = discountPercent > maxCashierDiscount;

  const validateBeforeSubmit = (): string | null => {
    if (cart.length === 0) return 'Add at least one medicine to the cart before checkout.';
    if (discountPercent < 0 || discountPercent > 100) return 'Discount must be between 0% and 100%.';

    for (const item of cart) {
      if (item.medicine.isPrescriptionOnly) {
        const hasRef =
          Boolean(item.prescriptionReferenceNumber.trim()) ||
          Boolean(cartPrescriptionRef.trim());
        if (!hasRef) {
          return `Prescription reference number is required for ${item.medicine.medicineName}.`;
        }
      }
    }

    if (!isCashier && exceedsCashierLimit && !discountReason.trim()) {
      return 'A discount reason is required when exceeding the cashier discount limit.';
    }

    const received = Number.parseFloat(amountReceived);
    if (Number.isNaN(received) || received < totals.grandTotal) {
      return `Amount received must be at least ${formatEtb(totals.grandTotal)}.`;
    }

    if (paymentMethod !== 'Cash' && !paymentReference.trim()) {
      return `A payment reference is required for ${paymentMethod}.`;
    }

    return null;
  };

  const submitSale = async (approval?: {
    discountReason: string;
    approverUsername: string;
    approverPassword: string;
  }) => {
    setSubmitting(true);
    setSubmitError(null);
    setApprovalError(null);

    const payload: CreateSaleRequest = {
      items: cart.map((i) => ({
        medicineId: i.medicine.medicineId,
        quantity: i.quantity,
        prescriptionReferenceNumber: i.prescriptionReferenceNumber.trim() || null,
      })),
      discountPercent,
      discountReason: approval?.discountReason ?? (discountReason.trim() || null),
      approverUsername: approval?.approverUsername ?? null,
      approverPassword: approval?.approverPassword ?? null,
      prescriptionReferenceNumber: cartPrescriptionRef.trim() || null,
      paymentMethod,
      amountReceived: Number.parseFloat(amountReceived),
      paymentReference: paymentMethod === 'Cash' ? null : paymentReference.trim(),
    };

    try {
      const created = await salesApi.createSale(payload);
      setApprovalModalOpen(false);
      showToast(`Sale ${created.receiptNumber} completed successfully.`, 'success');
      navigate(`/sales/${created.saleId}/receipt`);
    } catch (err) {
      const msg =
        err instanceof ApiError ? err.message : 'Failed to complete sale. Please try again.';
      if (approval) {
        setApprovalError(msg);
      } else {
        setSubmitError(msg);
      }
    } finally {
      setSubmitting(false);
    }
  };

  const handleCheckoutClick = () => {
    const validationError = validateBeforeSubmit();
    if (validationError) {
      setSubmitError(validationError);
      return;
    }

    if (isCashier && exceedsCashierLimit) {
      setApprovalError(null);
      setApprovalModalOpen(true);
      return;
    }

    void submitSale();
  };

  const totalCartUnits = cart.reduce((sum, i) => sum + i.quantity, 0);

  return (
    <div>
      {settingsError && (
        <div style={{ marginBottom: 16 }}>
          <AlertBanner tone="warning" title="Settings Warning">
            {settingsError} Using default VAT (<span className="mono">15%</span>) and cashier discount
            limit (<span className="mono">5%</span>) for preview; the server remains authoritative.
          </AlertBanner>
        </div>
      )}

      <div className="sales-pos-tabs">
        <Button
          variant={mobileTab === 'catalog' ? 'primary' : 'secondary'}
          onClick={() => setMobileTab('catalog')}
        >
          Medicine Catalog
        </Button>
        <Button
          variant={mobileTab === 'cart' ? 'primary' : 'secondary'}
          onClick={() => setMobileTab('cart')}
        >
          <ShoppingCart size={15} />
          Cart ({totalCartUnits})
        </Button>
      </div>

      <div className="sales-pos-grid">
        <div className={mobileTab !== 'catalog' ? 'sales-pos-panel-hidden-mobile' : ''}>
          <MedicineSearch
            cartQuantities={cartQuantities}
            onAddMedicine={handleAddMedicine}
          />
        </div>

        <div
          className={`card sales-cart-panel ${
            mobileTab !== 'cart' ? 'sales-pos-panel-hidden-mobile' : ''
          }`}
        >
          <div className="card-header" style={{ marginBottom: 0 }}>
            <h2 className="section-title">Current Sale Cart ({totalCartUnits} Items)</h2>
          </div>

          <SalesCart
            items={cart}
            cartPrescriptionRef={cartPrescriptionRef}
            onCartPrescriptionRefChange={setCartPrescriptionRef}
            onUpdateQuantity={handleUpdateQuantity}
            onUpdateItemPrescription={handleUpdateItemPrescription}
            onRemoveItem={handleRemoveItem}
            onClearCart={handleClearCart}
          />

          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <InputField
              label={`Discount % (Cashier limit: ${maxCashierDiscount}%)`}
              type="number"
              min="0"
              max="100"
              step="0.5"
              value={discountPercentInput}
              onChange={(e) => setDiscountPercentInput(e.target.value)}
              error={
                discountPercent < 0 || discountPercent > 100
                  ? 'Discount must be between 0 and 100.'
                  : undefined
              }
            />

            {!isCashier && exceedsCashierLimit && (
              <TextAreaField
                label="Discount Reason *"
                placeholder="Required for discounts above the cashier limit..."
                value={discountReason}
                onChange={(e) => setDiscountReason(e.target.value)}
                rows={2}
              />
            )}

            {isCashier && exceedsCashierLimit && (
              <AlertBanner tone="warning" title="Approval Required">
                Discounts above <span className="mono">{maxCashierDiscount}%</span> require
                Pharmacist or Administrator approval at checkout.
              </AlertBanner>
            )}
          </div>

          <div className="sales-totals-box">
            <div className="sales-total-row">
              <span>Subtotal</span>
              <span className="mono">{formatEtb(totals.subtotal)}</span>
            </div>
            <div className="sales-total-row">
              <span>Discount ({discountPercent}%)</span>
              <span className="mono">− {formatEtb(totals.discountAmount)}</span>
            </div>
            <div className="sales-total-row">
              <span>Discounted Subtotal</span>
              <span className="mono">{formatEtb(totals.discountedSubtotal)}</span>
            </div>
            <div className="sales-total-row">
              <span>VAT ({vatRate}%)</span>
              <span className="mono">{formatEtb(totals.vatAmount)}</span>
            </div>
            <div className="sales-total-row sales-total-row-grand">
              <span>Grand Total</span>
              <span className="mono" style={{ color: 'var(--color-primary)' }}>
                {formatEtb(totals.grandTotal)}
              </span>
            </div>
          </div>

          <PaymentSection
            paymentMethod={paymentMethod}
            amountReceived={amountReceived}
            paymentReference={paymentReference}
            grandTotal={totals.grandTotal}
            onPaymentMethodChange={(m) => {
              setPaymentMethod(m);
              if (m === 'Cash') {
                setPaymentReference('');
              }
            }}
            onAmountReceivedChange={setAmountReceived}
            onPaymentReferenceChange={setPaymentReference}
          />

          {submitError && (
            <AlertBanner tone="danger" title="Checkout Error">
              {submitError}
            </AlertBanner>
          )}

          <Button
            variant="primary"
            fullWidth
            disabled={submitting || cart.length === 0}
            onClick={handleCheckoutClick}
          >
            {submitting
              ? 'Processing Sale...'
              : isCashier && exceedsCashierLimit
                ? 'Request Approval & Complete Sale'
                : `Complete Sale · ${formatEtb(totals.grandTotal)}`}
          </Button>
        </div>
      </div>

      <DiscountApprovalModal
        open={approvalModalOpen}
        discountPercent={discountPercent}
        maxCashierDiscount={maxCashierDiscount}
        initialReason={discountReason}
        submitting={submitting}
        error={approvalError}
        onClose={() => setApprovalModalOpen(false)}
        onResetToLimit={() => {
          setDiscountPercentInput(String(maxCashierDiscount));
          setDiscountReason('');
          setApprovalError(null);
          setApprovalModalOpen(false);
        }}
        onConfirm={(approval) => {
          setDiscountReason(approval.discountReason);
          void submitSale(approval);
        }}
      />
    </div>
  );
}
