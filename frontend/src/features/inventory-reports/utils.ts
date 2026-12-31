import { ApiError } from '../../api/client';

export function toIso(d: Date): string {
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${d.getFullYear()}-${m}-${day}`;
}
export function todayIso(): string { return toIso(new Date()); }
export function firstOfMonthIso(): string { const d = new Date(); return toIso(new Date(d.getFullYear(), d.getMonth(), 1)); }

export function formatMoney(v: number | null | undefined): string {
  return new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(v ?? 0);
}
export function formatEtb(v: number | null | undefined): string { return `ETB ${formatMoney(v)}`; }

// The API returns UTC timestamps, sometimes without a trailing "Z".
export function formatDateTime(iso: string): string {
  const hasZone = /Z$|[+-]\d\d:\d\d$/.test(iso);
  const d = new Date(hasZone ? iso : `${iso}Z`);
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString();
}
export function signed(n: number): string { return n > 0 ? `+${n}` : `${n}`; }

export function errorMessage(e: unknown): string {
  if (e instanceof ApiError) return e.message;
  if (e instanceof Error) return e.message;
  return 'Something went wrong. Please try again.';
}

export function shortDay(isoDate: string): string {
  const d = new Date(`${isoDate}T00:00:00`);
  return Number.isNaN(d.getTime()) ? isoDate : d.toLocaleDateString(undefined, { weekday: 'short' });
}
