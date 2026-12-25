import type { ReactNode } from 'react';

export interface StatCardProps {
  label: string;
  value: ReactNode;
  subtitle?: ReactNode;
  className?: string;
}

export function StatCard({ label, value, subtitle, className = '' }: StatCardProps) {
  return (
    <div className={`stat-card ${className}`.trim()}>
      <div className="stat-card-label">{label}</div>
      <div className="stat-card-value">{value}</div>
      {subtitle && <div className="stat-card-sub">{subtitle}</div>}
    </div>
  );
}
