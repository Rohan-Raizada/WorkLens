import { useApi } from './data';

interface WorkProfile {
  tracksWork: boolean;
  keepsAllFeatures: boolean;
}

export const useWorkProfile = (): WorkProfile | undefined =>
  useApi<WorkProfile>('/overview/work').data;

/** False for HR and system administrators, who do not log time of their own. */
export function useTracksWork(): boolean {
  return useWorkProfile()?.tracksWork !== false;
}
