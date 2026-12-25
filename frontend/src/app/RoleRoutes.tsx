import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { RoleEditorPage } from '@/features/roles/RoleEditorPage';
import { RolesPage } from '@/features/roles/RolesPage';
import { Permissions } from '@/shared/constants/permissions';

function useRoleManager(): readonly string[] | null {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  return isAllowed(held, { any: [Permissions.RolesManage] }) ? held : null;
}

export function RoleListRoute(): React.JSX.Element {
  return useRoleManager() === null ? <ForbiddenPage /> : <RolesPage />;
}

export function RoleEditorRoute(): React.JSX.Element {
  const held = useRoleManager();
  return held === null ? <ForbiddenPage /> : <RoleEditorPage held={held} />;
}
