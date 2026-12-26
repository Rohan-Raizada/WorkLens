import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { BlockerTypesPage } from '@/features/blockerTypes/BlockerTypesPage';
import { HolidaysPage } from '@/features/holidays/HolidaysPage';
import { LeaveTypesPage } from '@/features/leaveTypes/LeaveTypesPage';
import { Permissions } from '@/shared/constants/permissions';

function useHolds(permission: string): boolean {
  const { state } = useAuth();
  const held = state.status === 'authenticated' ? state.user.permissions : [];
  return isAllowed(held, { any: [permission] });
}

export function LeaveTypeListRoute(): React.JSX.Element {
  return useHolds(Permissions.LeaveTypesManage) ? <LeaveTypesPage /> : <ForbiddenPage />;
}

export function BlockerTypeListRoute(): React.JSX.Element {
  return useHolds(Permissions.BlockerTypesManage) ? <BlockerTypesPage /> : <ForbiddenPage />;
}

export function HolidayListRoute(): React.JSX.Element {
  return useHolds(Permissions.HolidaysManage) ? <HolidaysPage /> : <ForbiddenPage />;
}
