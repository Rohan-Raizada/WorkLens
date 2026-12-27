import { AppRoutes } from '@/shared/constants/appRoutes';
import { Permissions as P } from '@/shared/constants/permissions';
import { useApi } from './data';

/** The setup checklist leaves the menu once every step is done. */
function useFinishedSetup(permissions: readonly string[]): string[] {
  const canAsk = permissions.includes(P.SettingsManage);
  const steps = useApi<{ done: boolean }[]>('/overview/setup', canAsk);
  const isDone = Array.isArray(steps.data) && steps.data.every((step) => step.done);
  return isDone ? [AppRoutes.SetupChecklist] : [];
}

/** Menu entries of features an administrator has switched off, and of finished chores. */
export function useHiddenRoutes(permissions: readonly string[]): string[] {
  const finished = useFinishedSetup(permissions);
  const switches = useApi<{ key: string; enabled: boolean }[]>('/overview/switches');
  const all = Array.isArray(switches.data) ? switches.data : [];
  const off = all.filter((entry) => !entry.enabled).map((entry) => `/${entry.key}`);
  return [...off, ...finished];
}
