import { AlertsPanel } from './AlertsPanel';
import './inventory.css';

export function AlertsPage() {
  return (
    <div className="inv-page">
      <div>
        <p className="text-muted">Medicines at or below reorder level, and batches that are expired or close to expiry.</p>
      </div>
      <AlertsPanel />
    </div>
  );
}
