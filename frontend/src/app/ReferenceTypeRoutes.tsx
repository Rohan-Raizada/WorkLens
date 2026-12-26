import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { BlockerTypesPage } from '@/features/blockerTypes/BlockerTypesPage';
import { HolidaysPage } from '@/features/holidays/HolidaysPage';
import { LeaveTypesPage } from '@/features/leaveTypes/LeaveTypesPage';
import { TeamPage } from '@/features/teams/TeamPage';
import { TeamsPage } from '@/features/teams/TeamsPage';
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

export function TeamListRoute(): React.JSX.Element {
  return useHolds(Permissions.TeamsManage) ? <TeamsPage /> : <ForbiddenPage />;
}

export function TeamDetailRoute(): React.JSX.Element {
  return useHolds(Permissions.TeamsManage) ? <TeamPage /> : <ForbiddenPage />;
}
