import { ForbiddenPage, PlaceholderPage } from '@/app/pages/StatusPages';
import type { NavigationItem } from '@/app/navigation.config';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';

/** A menu destination whose screen is not built yet, already guarded by its permissions. */
export function GuardedPage({ item }: { item: NavigationItem }): React.JSX.Element {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  const requirement = item.any === undefined ? {} : { any: item.any };
  return isAllowed(held, requirement) ? <PlaceholderPage title={item.label} /> : <ForbiddenPage />;
}
