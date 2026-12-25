import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { OfficesPage } from '@/features/offices/OfficesPage';
import { Permissions } from '@/shared/constants/permissions';

export function OfficeListRoute(): React.JSX.Element {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  const allowed = isAllowed(held, { any: [Permissions.OfficesManage] });
  return allowed ? <OfficesPage /> : <ForbiddenPage />;
}
