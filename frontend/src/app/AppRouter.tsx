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
import { AppRoutes } from '@/shared/constants/appRoutes';

const builtRoutes: readonly string[] = [
  AppRoutes.Dashboard,
  AppRoutes.Roles,
  AppRoutes.Employees,
  AppRoutes.Offices,
  AppRoutes.Categories,
  AppRoutes.ActivityTypes,
  AppRoutes.Settings,
];
const unbuiltPages = navigationItems.filter((item) => !builtRoutes.includes(item.route));

export function AppRouter(): React.JSX.Element {
  return (
    <Routes>
      <Route element={<AnonymousOnly />}>
        <Route path={AppRoutes.Login} element={<LoginPage />} />
        <Route path={AppRoutes.SessionExpired} element={<SessionExpiredPage />} />
      </Route>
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
          <Route path={AppRoutes.Offices} element={<OfficeListRoute />} />
          <Route path={AppRoutes.Categories} element={<CategoryListRoute />} />
          <Route path={AppRoutes.ActivityTypes} element={<ActivityTypeListRoute />} />
          <Route path={AppRoutes.Settings} element={<SettingsRoute />} />
          {unbuiltPages.map((item) => (
            <Route key={item.route} path={item.route} element={<GuardedPage item={item} />} />
          ))}
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
