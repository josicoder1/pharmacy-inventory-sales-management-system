import { useState } from 'react';
import { Download } from 'lucide-react';
import { Button, useToast } from '../../components/ui';
import type { ExportFormat } from './types';
import { errorMessage, formatMoney } from './utils';

export function ExportButtons({ onExport }: { onExport: (format: ExportFormat) => Promise<void> }) {
  const { showToast } = useToast();
  const [busy, setBusy] = useState<ExportFormat | null>(null);

  async function run(format: ExportFormat) {
    setBusy(format);
    try {
      await onExport(format);
      showToast(`${format === 'pdf' ? 'PDF' : 'Excel'} file downloaded.`);
    } catch (e) {
      showToast(errorMessage(e), 'error');
    } finally {
      setBusy(null);
    }
  }

  return (
    <div className="inv-actions no-print">
      <Button variant="secondary" size="sm" disabled={busy !== null} onClick={() => void run('pdf')}>
        <Download size={14} /> {busy === 'pdf' ? 'Preparing…' : 'Export PDF'}
      </Button>
      <Button variant="secondary" size="sm" disabled={busy !== null} onClick={() => void run('xlsx')}>
        <Download size={14} /> {busy === 'xlsx' ? 'Preparing…' : 'Export Excel'}
      </Button>
    </div>
  );
}

export interface BarPoint { key?: string; label: string; title?: string; value: number; highlight?: boolean }

export function BarChart({ points, showValues = true }: { points: BarPoint[]; showValues?: boolean }) {
  const max = Math.max(...points.map((p) => p.value), 1);
  return (
    <div className="inv-bars">
      {points.map((p, i) => (
        <div key={p.key ?? `${p.label}-${i}`} className="inv-bar-col">
          {showValues && <div className="inv-bar-value mono">{p.value === 0 ? '–' : formatMoney(p.value)}</div>}
          <div className="inv-bar-track">
            <div
              className="inv-bar"
              title={`${p.title ?? p.label}: ${formatMoney(p.value)}`}
              style={{ height: `${(p.value / max) * 100}%`, background: p.highlight ? '#2563eb' : '#bcd0f7' }}
            />
          </div>
          <div className="inv-bar-label">{p.label}</div>
        </div>
      ))}
    </div>
  );
}
