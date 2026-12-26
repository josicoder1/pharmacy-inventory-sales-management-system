import { useEffect, useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { ArrowLeft, Printer, RotateCcw } from 'lucide-react';
import { ApiError } from '../../../api/client';
import { AlertBanner, Button } from '../../../components/ui';
import { ReceiptView } from '../components/ReceiptView';
import { salesApi } from '../salesApi';
import type { SaleReceiptResponse } from '../salesTypes';
import '../sales.css';

export function ReceiptPage() {
  const { saleId } = useParams<{ saleId: string }>();
  const [searchParams, setSearchParams] = useSearchParams();
  const navigate = useNavigate();

  const numericSaleId = Number(saleId);
  const reprint = searchParams.get('reprint') === 'true';

  const [receipt, setReceipt] = useState<SaleReceiptResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!Number.isInteger(numericSaleId) || numericSaleId <= 0) {
      setError('Invalid sale ID.');
      setLoading(false);
      return;
    }

    let active = true;
    setLoading(true);
    setError(null);

    (async () => {
      try {
        const data = await salesApi.getReceipt(numericSaleId, reprint);
        if (active) setReceipt(data);
      } catch (err) {
        if (active) {
          setError(
            err instanceof ApiError ? err.message : 'Unable to load customer receipt.',
          );
        }
      } finally {
        if (active) setLoading(false);
      }
    })();

    return () => {
      active = false;
    };
  }, [numericSaleId, reprint]);

  return (
    <div className="sales-receipt-shell">
      <div className="sales-receipt-toolbar no-print">
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <Button variant="secondary" onClick={() => navigate('/sales')}>
            <ArrowLeft size={15} />
            Sales History
          </Button>
          <Button variant="secondary" onClick={() => navigate('/pos')}>
            New Sale (POS)
          </Button>
        </div>

        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          {!reprint && receipt && (
            <Button
              variant="tint"
              onClick={() => setSearchParams({ reprint: 'true' })}
            >
              <RotateCcw size={15} />
              Mark as Reprint
            </Button>
          )}
          {receipt && (
            <Button variant="primary" onClick={() => window.print()}>
              <Printer size={15} />
              Print Receipt
            </Button>
          )}
        </div>
      </div>

      {loading ? (
        <div className="card">
          <div className="empty-state">Loading receipt...</div>
        </div>
      ) : error ? (
        <AlertBanner tone="danger" title="Receipt Unavailable">
          {error}
        </AlertBanner>
      ) : receipt ? (
        <ReceiptView receipt={receipt} />
      ) : null}
    </div>
  );
}
