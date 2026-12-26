import { InputField } from '../../../components/ui';
import type { PaymentMethod } from '../salesTypes';
import { formatEtb, roundMoney } from '../salesUtils';

interface PaymentSectionProps {
  paymentMethod: PaymentMethod;
  amountReceived: string;
  paymentReference: string;
  grandTotal: number;
  onPaymentMethodChange: (method: PaymentMethod) => void;
  onAmountReceivedChange: (value: string) => void;
  onPaymentReferenceChange: (value: string) => void;
}

const PAYMENT_METHODS: PaymentMethod[] = ['Cash', 'Mobile money', 'Bank transfer'];

export function PaymentSection({
  paymentMethod,
  amountReceived,
  paymentReference,
  grandTotal,
  onPaymentMethodChange,
  onAmountReceivedChange,
  onPaymentReferenceChange,
}: PaymentSectionProps) {
  const parsedAmount = Number.parseFloat(amountReceived);
  const effectiveAmount = Number.isNaN(parsedAmount) ? 0 : parsedAmount;
  const changeAmount =
    paymentMethod === 'Cash' ? roundMoney(Math.max(0, effectiveAmount - grandTotal)) : 0;
  const isCashShort = paymentMethod === 'Cash' && effectiveAmount < grandTotal;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div>
        <div className="form-label" style={{ marginBottom: 6 }}>
          Payment Method
        </div>
        <div className="sales-payment-methods">
          {PAYMENT_METHODS.map((method) => (
            <button
              key={method}
              type="button"
              className={`sales-payment-pill ${
                paymentMethod === method ? 'sales-payment-pill-active' : ''
              }`}
              onClick={() => onPaymentMethodChange(method)}
            >
              {method}
            </button>
          ))}
        </div>
      </div>

      {paymentMethod === 'Cash' ? (
        <>
          <InputField
            label="Amount Received (ETB) *"
            type="number"
            min="0"
            step="0.01"
            value={amountReceived}
            onChange={(e) => onAmountReceivedChange(e.target.value)}
            error={
              isCashShort
                ? `Amount received must be at least ${formatEtb(grandTotal)}.`
                : undefined
            }
          />
          <div className="sales-total-row">
            <span>Change Due</span>
            <span className="mono" style={{ fontWeight: 700, color: 'var(--color-success)' }}>
              {formatEtb(changeAmount)}
            </span>
          </div>
        </>
      ) : (
        <>
          <InputField
            label="Payment Reference *"
            placeholder={
              paymentMethod === 'Mobile money'
                ? 'e.g. MM-TXN-90812'
                : 'e.g. BANK-REF-2026-01'
            }
            value={paymentReference}
            onChange={(e) => onPaymentReferenceChange(e.target.value)}
            error={
              !paymentReference.trim()
                ? `A payment reference is required for ${paymentMethod}.`
                : undefined
            }
          />
          <InputField
            label="Amount Received (ETB)"
            type="number"
            min="0"
            step="0.01"
            value={amountReceived}
            onChange={(e) => onAmountReceivedChange(e.target.value)}
            error={
              effectiveAmount < grandTotal
                ? `Amount must be at least ${formatEtb(grandTotal)}.`
                : undefined
            }
          />
        </>
      )}
    </div>
  );
}
