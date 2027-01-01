import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { CategoriesPage } from '@/features/categories/CategoriesPage';
import { Permissions } from '@/shared/constants/permissions';

export function CategoryListRoute(): React.JSX.Element {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  const allowed = isAllowed(held, { any: [Permissions.CategoriesManage] });
  return allowed ? <CategoriesPage /> : <ForbiddenPage />;
}
