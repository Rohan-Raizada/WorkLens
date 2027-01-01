import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { ActivityTypesPage } from '@/features/activityTypes/ActivityTypesPage';
import { Permissions } from '@/shared/constants/permissions';

export function ActivityTypeListRoute(): React.JSX.Element {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  const allowed = isAllowed(held, { any: [Permissions.ActivityTypesManage] });
  return allowed ? <ActivityTypesPage /> : <ForbiddenPage />;
}
