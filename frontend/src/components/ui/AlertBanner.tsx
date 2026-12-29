import type { ReactNode } from 'react';
import { AlertCircle, AlertTriangle, CheckCircle2, Info } from 'lucide-react';

export type AlertTone = 'info' | 'warning' | 'danger' | 'success';

export interface AlertBannerProps {
  tone?: AlertTone;
  title?: string;
  children: ReactNode;
  className?: string;
}

const ICONS: Record<AlertTone, typeof Info> = {
  info: Info,
  warning: AlertTriangle,
  danger: AlertCircle,
  success: CheckCircle2,
};

export function AlertBanner({ tone = 'info', title, children, className = '' }: AlertBannerProps) {
  const Icon = ICONS[tone];
  return (
    <div className={`alert-banner alert-${tone} ${className}`.trim()} role="alert">
      <Icon size={16} className="alert-banner-icon" />
      <div>
        {title && <div className="alert-banner-title">{title}</div>}
        <div>{children}</div>
      </div>
    </div>
  );
}
