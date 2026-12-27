import { AppRoutes } from '@/shared/constants/appRoutes';
import { Permissions as P } from '@/shared/constants/permissions';
import { useApi } from './data';
import { useWorkProfile } from './useTracksWork';

/** The setup checklist leaves the menu once every step is done. */
function useFinishedSetup(permissions: readonly string[]): string[] {
  const canAsk = permissions.includes(P.SettingsManage);
  const steps = useApi<{ done: boolean }[]>('/overview/setup', canAsk);
  const isDone = Array.isArray(steps.data) && steps.data.every((step) => step.done);
  return isDone ? [AppRoutes.SetupChecklist] : [];
}

/**
 * Menu entries of switched-off features and of finished chores. The system administrator keeps the
 * switched-off features.
 */
export function useHiddenRoutes(permissions: readonly string[]): string[] {
  const finished = useFinishedSetup(permissions);
  const switches = useApi<{ key: string; enabled: boolean }[]>('/overview/switches');
  const keepsAll = useWorkProfile()?.keepsAllFeatures === true;
  const all = Array.isArray(switches.data) && !keepsAll ? switches.data : [];
  const off = all.filter((entry) => !entry.enabled).map((entry) => `/${entry.key}`);
  return [...off, ...finished];
}
