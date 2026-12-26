import { ForbiddenPage } from '@/app/pages/StatusPages';
import { isAllowed } from '@/features/auth/access';
import { useAuth } from '@/features/auth/AuthContext';

interface GateProps {
  any: readonly string[];
  children: (can: (permission: string) => boolean, userId: string) => React.ReactNode;
}

/** Shows the page only to somebody holding one of the permissions; none means signed in. */
export function Gate({ any, children }: GateProps): React.JSX.Element {
  const { state } = useAuth();
  if (state.status !== 'authenticated') return <ForbiddenPage />;
  const { permissions, id } = state.user;
  if (any.length > 0 && !isAllowed(permissions, { any })) return <ForbiddenPage />;
  return <>{children((permission) => isAllowed(permissions, { any: [permission] }), id)}</>;
}

export const gated = (any: readonly string[], page: React.ReactNode): React.JSX.Element => (
  <Gate any={any}>{() => page}</Gate>
);
