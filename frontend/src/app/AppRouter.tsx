import { workRoutes } from '@/app/WorkRoutes';
import {
  BlockerTypeListRoute,
  HolidayListRoute,
  LeaveTypeListRoute,
  TeamDetailRoute,
  TeamListRoute,
} from '@/app/ReferenceTypeRoutes';
import { ProjectDetailRoute, ProjectListRoute } from '@/app/ProjectRoutes';
import { SettingsRoute } from '@/app/SettingsRoutes';
import { ActivityTypeListRoute } from '@/app/ActivityTypeRoutes';
import { CategoryListRoute } from '@/app/CategoryRoutes';
import { Route, Routes } from 'react-router';
import { AppShell } from '@/app/AppShell';
import { EmployeeDetailRoute, EmployeeListRoute, NewEmployeeRoute } from '@/app/EmployeeRoutes';
import { navigationItems } from '@/app/navigation.config';
import { HomePage } from '@/app/pages/HomePage';
import { NotFoundPage, SessionExpiredPage } from '@/app/pages/StatusPages';
import { OfficeListRoute } from '@/app/OfficeRoutes';
import { GuardedPage } from '@/app/RequirePermission';
import { RoleEditorRoute, RoleListRoute } from '@/app/RoleRoutes';
import { ChangePasswordPage } from '@/features/auth/ChangePasswordPage';
import { AnonymousOnly, ProtectedRoute } from '@/features/auth/guards';
import { LoginPage } from '@/features/auth/LoginPage';
import { ForgotPasswordPage } from '@/features/auth/ForgotPasswordPage';
import { ResetPasswordPage } from '@/features/auth/ResetPasswordPage';
import { AppRoutes } from '@/shared/constants/appRoutes';

const builtRoutes: readonly string[] = [
  AppRoutes.Dashboard,
  AppRoutes.Roles,
  AppRoutes.Employees,
  AppRoutes.Offices,
  AppRoutes.Categories,
  AppRoutes.ActivityTypes,
  AppRoutes.LeaveTypes,
  AppRoutes.BlockerTypes,
  AppRoutes.Holidays,
  AppRoutes.Teams,
  AppRoutes.Settings,
  AppRoutes.Projects,
  AppRoutes.MyDay,
  AppRoutes.Tasks,
  AppRoutes.Blockers,
  AppRoutes.Leave,
  AppRoutes.Timesheets,
  AppRoutes.Events,
  AppRoutes.Reports,
  AppRoutes.Notifications,
  AppRoutes.AuditLog,
  AppRoutes.EmployeeImport,
  AppRoutes.SetupChecklist,
];
const unbuiltPages = navigationItems.filter((item) => !builtRoutes.includes(item.route));

/** The reference data screens an administrator maintains. */
const configurationRoutes = (): React.JSX.Element => (
  <>
    <Route path={AppRoutes.Offices} element={<OfficeListRoute />} />
    <Route path={AppRoutes.Categories} element={<CategoryListRoute />} />
    <Route path={AppRoutes.ActivityTypes} element={<ActivityTypeListRoute />} />
    <Route path={AppRoutes.LeaveTypes} element={<LeaveTypeListRoute />} />
    <Route path={AppRoutes.BlockerTypes} element={<BlockerTypeListRoute />} />
    <Route path={AppRoutes.Holidays} element={<HolidayListRoute />} />
    <Route path={AppRoutes.Teams} element={<TeamListRoute />} />
    <Route path={`${AppRoutes.Teams}/:teamId`} element={<TeamDetailRoute />} />
    <Route path={AppRoutes.Settings} element={<SettingsRoute />} />
  </>
);

/** Pages that need no session; a reset link must open even when somebody is signed in. */
const signedOutRoutes = (): React.JSX.Element => (
  <>
    <Route element={<AnonymousOnly />}>
      <Route path={AppRoutes.Login} element={<LoginPage />} />
      <Route path={AppRoutes.SessionExpired} element={<SessionExpiredPage />} />
      <Route path={AppRoutes.PasswordForgot} element={<ForgotPasswordPage />} />
    </Route>
    <Route path={AppRoutes.PasswordReset} element={<ResetPasswordPage />} />
  </>
);

export function AppRouter(): React.JSX.Element {
  return (
    <Routes>
      {signedOutRoutes()}
      <Route element={<ProtectedRoute />}>
        <Route element={<AppShell />}>
          <Route path={AppRoutes.Dashboard} element={<HomePage />} />
          <Route path={AppRoutes.PasswordChange} element={<ChangePasswordPage />} />
          <Route path={AppRoutes.Roles} element={<RoleListRoute />} />
          <Route path={AppRoutes.RoleNew} element={<RoleEditorRoute />} />
          <Route path={AppRoutes.RoleDetail} element={<RoleEditorRoute />} />
          <Route path={AppRoutes.Employees} element={<EmployeeListRoute />} />
          <Route path={AppRoutes.EmployeeNew} element={<NewEmployeeRoute />} />
          <Route path={AppRoutes.EmployeeDetail} element={<EmployeeDetailRoute />} />
          {configurationRoutes()}
          {workRoutes()}
          <Route path={AppRoutes.Projects} element={<ProjectListRoute />} />
          <Route path={AppRoutes.ProjectDetail} element={<ProjectDetailRoute />} />
          {unbuiltPages.map((item) => (
            <Route key={item.route} path={item.route} element={<GuardedPage item={item} />} />
          ))}
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
