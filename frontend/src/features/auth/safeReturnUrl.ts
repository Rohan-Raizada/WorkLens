import { AppRoutes } from '@/shared/constants/appRoutes';

const registeredPaths: readonly string[] = Object.values(AppRoutes);

/** Only a path inside this app is honoured, to prevent open redirects (AUTH-01 rule 10). */
export function safeReturnUrl(returnUrl: string | null): string {
  if (!returnUrl?.startsWith('/')) return AppRoutes.Dashboard;

  const path = returnUrl.split(/[?#]/)[0] ?? '';
  return registeredPaths.includes(path) ? returnUrl : AppRoutes.Dashboard;
}
