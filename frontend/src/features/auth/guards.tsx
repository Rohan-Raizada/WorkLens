import { Navigate, Outlet, useLocation, useSearchParams } from 'react-router';
import { useAuth } from '@/features/auth/AuthContext';
import type { AuthState } from '@/features/auth/authTypes';
import { safeReturnUrl } from '@/features/auth/safeReturnUrl';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { AppRoutes } from '@/shared/constants/appRoutes';

type Anonymous = Extract<AuthState, { status: 'anonymous' }>;

function signInRedirect({ reason }: Anonymous, from: string): string {
  if (reason === 'signedOut' || reason === 'signOutUnconfirmed') return AppRoutes.Login;
  const target = reason === 'expired' ? AppRoutes.SessionExpired : AppRoutes.Login;
  return `${target}?returnUrl=${encodeURIComponent(from)}`;
}

export function ProtectedRoute(): React.JSX.Element {
  const { state, reload } = useAuth();
  const { pathname, search } = useLocation();
  if (state.status === 'loading') return <FullPageSpinner />;
  if (state.status === 'failed') return <LoadFailed onRetry={reload} />;
  if (state.status === 'anonymous') {
    return <Navigate to={signInRedirect(state, pathname + search)} replace />;
  }

  const mustLeave = state.user.mustChangePassword && pathname !== AppRoutes.PasswordChange;
  return mustLeave ? <Navigate to={AppRoutes.PasswordChange} replace /> : <Outlet />;
}

/** Sign-in pages: a signed-in user is sent on to where they were going. */
export function AnonymousOnly(): React.JSX.Element {
  const { state } = useAuth();
  const [query] = useSearchParams();
  if (state.status === 'loading') return <FullPageSpinner />;
  if (state.status !== 'authenticated') return <Outlet />;

  const target = state.user.mustChangePassword
    ? AppRoutes.PasswordChange
    : safeReturnUrl(query.get('returnUrl'));
  return <Navigate to={target} replace />;
}
