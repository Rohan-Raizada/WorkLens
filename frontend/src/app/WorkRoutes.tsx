import { Route } from 'react-router';
import { Gate, gated } from '@/app/Gate';
import { AuditPage } from '@/features/work/AuditPage';
import { BlockersPage } from '@/features/work/BlockersPage';
import { EventsPage } from '@/features/work/EventsPage';
import { ImportPage } from '@/features/work/ImportPage';
import { LeavePage } from '@/features/work/LeavePage';
import { MyDayPage } from '@/features/work/MyDayPage';
import { NotificationsPage } from '@/features/work/Notifications';
import { PhotoCard } from '@/features/work/PhotoCard';
import { ReportsPage } from '@/features/work/ReportsPage';
import { ReviewPackPage } from '@/features/work/ReviewPackPage';
import { SetupPage } from '@/features/work/SetupPage';
import { TaskPage } from '@/features/work/TaskPage';
import { TasksPage } from '@/features/work/TasksPage';
import { TimesheetsPage } from '@/features/work/TimesheetsPage';
import { ProfilePage } from '@/features/profile/ProfilePage';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { Permissions as P } from '@/shared/constants/permissions';

const myDay = gated([P.WorklogsCreate, P.SettingsManage], <MyDayPage />);

const tasks = (
  <Gate any={[P.TasksView]}>{(can) => <TasksPage canManage={can(P.TasksManage)} />}</Gate>
);

const task = (
  <Gate any={[P.TasksView]}>{(can) => <TaskPage canManage={can(P.TasksManage)} />}</Gate>
);

const blockers = (
  <Gate any={[P.BlockersView]}>
    {(can) => <BlockersPage canRaise={can(P.BlockersRaise)} canResolve={can(P.BlockersResolve)} />}
  </Gate>
);

const dailyRoutes = (): React.JSX.Element => (
  <>
    <Route path={AppRoutes.MyDay} element={myDay} />
    <Route path={AppRoutes.Tasks} element={tasks} />
    <Route path={`${AppRoutes.Tasks}/:taskId`} element={task} />
    <Route path={AppRoutes.Blockers} element={blockers} />
  </>
);

const leave = (
  <Gate any={[P.LeavesApply]}>{(can) => <LeavePage canApprove={can(P.LeavesApprove)} />}</Gate>
);

const timesheets = (
  <Gate any={[P.TimesheetsSubmit, P.TimesheetsApprove]}>
    {(can) => (
      <TimesheetsPage canApprove={can(P.TimesheetsApprove)} canUnlock={can(P.TimesheetsUnlock)} />
    )}
  </Gate>
);

const events = (
  <Gate any={[P.EventsView]}>
    {(can) => <EventsPage canManage={can(P.EventsManage)} canMark={can(P.EventsAttendanceMark)} />}
  </Gate>
);

const reports = (
  <Gate any={[P.ReportsViewSelf]}>
    {(can) => (
      <ReportsPage
        canExport={can(P.ReportsExport)}
        canReview={can(P.ReportsViewTeam)}
        canSeeAll={can(P.ReportsViewAll)}
      />
    )}
  </Gate>
);

const review = (
  <Gate any={[P.ReportsViewTeam]}>
    {(can) => <ReviewPackPage canExport={can(P.ReportsExport)} />}
  </Gate>
);

const profile = (
  <Gate any={[]}>
    {(_, userId) => (
      <>
        <ProfilePage />
        <PhotoCard employeeId={userId} />
      </>
    )}
  </Gate>
);

const otherRoutes = (): React.JSX.Element => (
  <>
    <Route path={AppRoutes.Leave} element={leave} />
    <Route path={AppRoutes.Timesheets} element={timesheets} />
    <Route path={AppRoutes.Events} element={events} />
    <Route path={AppRoutes.Reports} element={reports} />
    <Route path={AppRoutes.ReviewPack} element={review} />
    <Route path={AppRoutes.Profile} element={profile} />
    <Route path={AppRoutes.Notifications} element={<NotificationsPage />} />
    <Route path={AppRoutes.AuditLog} element={gated([P.AuditView], <AuditPage />)} />
    <Route path={AppRoutes.SetupChecklist} element={gated([P.SettingsManage], <SetupPage />)} />
    <Route path={AppRoutes.EmployeeImport} element={gated([P.EmployeesManage], <ImportPage />)} />
  </>
);

/** The daily work, time, event and overview screens. */
export const workRoutes = (): React.JSX.Element => (
  <>
    {dailyRoutes()}
    {otherRoutes()}
  </>
);
