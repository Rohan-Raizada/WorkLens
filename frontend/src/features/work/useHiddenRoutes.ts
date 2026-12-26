import { useApi } from './data';

/** Menu entries of features an administrator has switched off. */
export function useHiddenRoutes(): string[] {
  const switches = useApi<{ key: string; enabled: boolean }[]>('/overview/switches');
  const all = Array.isArray(switches.data) ? switches.data : [];
  return all.filter((entry) => !entry.enabled).map((entry) => `/${entry.key}`);
}
