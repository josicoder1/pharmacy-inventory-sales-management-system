import type { BadgeTone } from '../../components/ui';

export function roundMoney(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

export function formatEtb(amount: number | null | undefined): string {
  if (amount === null || amount === undefined || Number.isNaN(amount)) {
    return '—';
  }
  return `${amount.toLocaleString('en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })} ETB`;
}

export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return '—';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return new Intl.DateTimeFormat('en-US', {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date);
}

export function formatDateOnly(iso: string | null | undefined): string {
  if (!iso) return '—';
  const date = iso.includes('T') ? new Date(iso) : new Date(`${iso}T00:00:00`);
  if (Number.isNaN(date.getTime())) return iso;
  return new Intl.DateTimeFormat('en-US', {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
  }).format(date);
}

export function calculateSaleTotals(
  subtotal: number,
  discountPercent: number,
  vatRate: number,
) {
  const safeSubtotal = roundMoney(subtotal);
  const safeDiscountPct = Math.min(100, Math.max(0, discountPercent));
  const discountAmount = roundMoney((safeSubtotal * safeDiscountPct) / 100);
  const discountedSubtotal = roundMoney(safeSubtotal - discountAmount);
  const vatAmount = roundMoney((discountedSubtotal * vatRate) / 100);
  const grandTotal = roundMoney(discountedSubtotal + vatAmount);

  return {
    subtotal: safeSubtotal,
    discountAmount,
    discountedSubtotal,
    vatAmount,
    grandTotal,
  };
}

export function saleStatusTone(status: string): BadgeTone {
  switch (status) {
    case 'Completed':
      return 'success';
    case 'Cancelled':
      return 'danger';
    default:
      return 'neutral';
  }
}

export function isSameUtcDay(isoDate: string): boolean {
  const d = new Date(isoDate);
  if (Number.isNaN(d.getTime())) return false;
  const now = new Date();
  return (
    d.getUTCFullYear() === now.getUTCFullYear() &&
    d.getUTCMonth() === now.getUTCMonth() &&
    d.getUTCDate() === now.getUTCDate()
  );
}
