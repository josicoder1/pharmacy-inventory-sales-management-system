import { Badge, EmptyState } from '../components/ui';

export interface ModulePlaceholderProps {
  moduleName: string;
  owner: string;
  branch: string;
  stories: string;
}

export function ModulePlaceholder({ moduleName, owner, branch, stories }: ModulePlaceholderProps) {
  return (
    <div className="card">
      <EmptyState
        title={`${moduleName} — Ready for Implementation`}
        description={`Assigned to ${owner} (${stories}). Replace this placeholder inside your dedicated feature folder on branch ${branch}.`}
        action={<Badge tone="info">{branch}</Badge>}
      />
    </div>
  );
}
