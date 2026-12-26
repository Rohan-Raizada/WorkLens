import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';
import { ForbiddenPage } from '@/app/pages/StatusPages';
import { ProfilePage } from '@/features/profile/ProfilePage';
import { BlockersPage } from '@/features/work/BlockersPage';
import { EventsPage } from '@/features/work/EventsPage';
import { LeavePage } from '@/features/work/LeavePage';
import { MyDayPage } from '@/features/work/MyDayPage';
import { AuditPage, NotificationsPage, SetupPage } from '@/features/work/OverviewPages';
import { ReportsPage } from '@/features/work/ReportsPage';
import { TaskPage, TasksPage } from '@/features/work/TasksPage';
import { TimesheetsPage } from '@/features/work/TimesheetsPage';
import { ImportPage, PhotoCard } from '@/features/work/Uploads';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Permissions as P } from '@/shared/constants/permissions';
import { Route } from 'react-router';

interface GateProps {
  any: readonly string[];
  children: (can: (permission: string) => boolean, userId: string) => React.ReactNode;
}

function Gate({ any, children }: GateProps): React.JSX.Element {
  const { state } = useAuth();
  if (state.status !== 'authenticated') return <ForbiddenPage />;
  const { permissions, id } = state.user;
  if (any.length > 0 && !isAllowed(permissions, { any })) return <ForbiddenPage />;
  return <>{children((permission) => isAllowed(permissions, { any: [permission] }), id)}</>;
}

const gated = (any: readonly string[], page: React.ReactNode): React.JSX.Element => (
  <Gate any={any}>{() => page}</Gate>
);

/** The daily work, time, event and overview screens. */
export const workRoutes = (): React.JSX.Element => (
  <>
    <Route path={AppRoutes.MyDay} element={gated([P.WorklogsCreate], <MyDayPage />)} />
    <Route path={AppRoutes.Tasks} element={gated([P.TasksView], <TasksPage />)} />
    <Route path={`${AppRoutes.Tasks}/:taskId`} element={gated([P.TasksView], <TaskPage />)} />
    <Route path={AppRoutes.Blockers} element={gated([P.BlockersView], <BlockersPage />)} />
    <Route
      path={AppRoutes.Leave}
      element={
        <Gate any={[P.LeavesApply]}>
          {(can) => <LeavePage canApprove={can(P.LeavesApprove)} />}
        </Gate>
      }
    />
    <Route
      path={AppRoutes.Timesheets}
      element={
        <Gate any={[P.TimesheetsSubmit]}>
          {(can) => <TimesheetsPage canApprove={can(P.TimesheetsApprove)} />}
        </Gate>
      }
    />
    <Route
      path={AppRoutes.Events}
      element={
        <Gate any={[P.EventsView]}>
          {(can) => (
            <EventsPage canManage={can(P.EventsManage)} canMark={can(P.EventsAttendanceMark)} />
          )}
        </Gate>
      }
    />
    <Route
      path={AppRoutes.Reports}
      element={
        <Gate any={[P.ReportsViewSelf]}>
          {(can) => <ReportsPage canExport={can(P.ReportsExport)} />}
        </Gate>
      }
    />
    <Route path={AppRoutes.Notifications} element={<NotificationsPage />} />
    <Route path={AppRoutes.AuditLog} element={gated([P.AuditView], <AuditPage />)} />
    <Route path={AppRoutes.SetupChecklist} element={gated([P.SettingsManage], <SetupPage />)} />
    <Route path={AppRoutes.EmployeeImport} element={gated([P.EmployeesManage], <ImportPage />)} />
    <Route
      path={AppRoutes.Profile}
      element={
        <Gate any={[]}>
          {(_, userId) => (
            <>
              <ProfilePage />
              <PhotoCard employeeId={userId} />
            </>
          )}
        </Gate>
      }
    />
  </>
);
