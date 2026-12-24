import { Route, Routes } from 'react-router';
import { AppShell } from '@/app/AppShell';
import { navigationItems } from '@/app/navigation.config';
import { HomePage } from '@/app/pages/HomePage';
import { NotFoundPage, SessionExpiredPage } from '@/app/pages/StatusPages';
import { GuardedPage } from '@/app/RequirePermission';
import { ChangePasswordPage } from '@/features/auth/ChangePasswordPage';
import { AnonymousOnly, ProtectedRoute } from '@/features/auth/guards';
import { LoginPage } from '@/features/auth/LoginPage';
import { AppRoutes } from '@/shared/constants/appRoutes';

const unbuiltPages = navigationItems.filter((item) => item.route !== AppRoutes.Dashboard);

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
          {unbuiltPages.map((item) => (
            <Route key={item.route} path={item.route} element={<GuardedPage item={item} />} />
          ))}
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
