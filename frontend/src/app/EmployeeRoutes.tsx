import { useParams } from 'react-router';
import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { EmployeeDetailPage } from '@/features/employees/EmployeeDetailPage';
import { EmployeeSummaryPage } from '@/features/employees/EmployeeSummaryPage';
import { EmployeesPage } from '@/features/employees/EmployeesPage';
import { NewEmployeePage } from '@/features/employees/NewEmployeePage';
import { Permissions } from '@/shared/constants/permissions';

interface Viewer {
  id: string;
  canManage: boolean;
}

/** Null for somebody who may not see the directory. */
function useViewer(): Viewer | null {
  const { state } = useAuth();
  if (state.status !== 'authenticated') return null;
  const { permissions, id } = state.user;
  const canManage = isAllowed(permissions, { any: [Permissions.EmployeesManage] });
  const canView = canManage || isAllowed(permissions, { any: [Permissions.EmployeesView] });
  return canView ? { id, canManage } : null;
}

export function EmployeeListRoute(): React.JSX.Element {
  const viewer = useViewer();
  if (viewer === null) return <ForbiddenPage />;
  return <EmployeesPage currentUserId={viewer.id} canManage={viewer.canManage} />;
}

export function NewEmployeeRoute(): React.JSX.Element {
  return useViewer()?.canManage === true ? <NewEmployeePage /> : <ForbiddenPage />;
}

export function EmployeeDetailRoute(): React.JSX.Element {
  const viewer = useViewer();
  const { employeeId = '' } = useParams();
  if (viewer === null) return <ForbiddenPage />;
  return viewer.canManage ? (
    <EmployeeDetailPage employeeId={employeeId} currentUserId={viewer.id} />
  ) : (
    <EmployeeSummaryPage employeeId={employeeId} />
  );
}
