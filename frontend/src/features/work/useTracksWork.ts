import { useApi } from './data';

/** False for HR and system administrators, who do not log time of their own. */
export function useTracksWork(): boolean {
  const profile = useApi<{ tracksWork: boolean }>('/overview/work');
  return profile.data?.tracksWork !== false;
}
