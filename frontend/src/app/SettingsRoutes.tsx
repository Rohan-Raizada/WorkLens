import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { SettingsPage } from '@/features/settings/SettingsPage';
import { Permissions } from '@/shared/constants/permissions';

export function SettingsRoute(): React.JSX.Element {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  const allowed = isAllowed(held, { any: [Permissions.SettingsManage] });
  return allowed ? <SettingsPage /> : <ForbiddenPage />;
}
