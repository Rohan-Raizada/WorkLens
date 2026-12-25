import { useParams } from 'react-router';
import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { EmployeeDetailPage } from '@/features/employees/EmployeeDetailPage';
import { EmployeesPage } from '@/features/employees/EmployeesPage';
import { NewEmployeePage } from '@/features/employees/NewEmployeePage';
import { Permissions } from '@/shared/constants/permissions';

function useAccountManager(): string | null {
  const { state } = useAuth();
  if (state.status !== 'authenticated') return null;
  const allowed = isAllowed(state.user.permissions, { any: [Permissions.EmployeesManage] });
  return allowed ? state.user.id : null;
}

export function EmployeeListRoute(): React.JSX.Element {
  const userId = useAccountManager();
  return userId === null ? <ForbiddenPage /> : <EmployeesPage currentUserId={userId} />;
}

export function NewEmployeeRoute(): React.JSX.Element {
  return useAccountManager() === null ? <ForbiddenPage /> : <NewEmployeePage />;
}

export function EmployeeDetailRoute(): React.JSX.Element {
  const userId = useAccountManager();
  const { employeeId = '' } = useParams();
  if (userId === null) return <ForbiddenPage />;
  return <EmployeeDetailPage employeeId={employeeId} currentUserId={userId} />;
}
