import {
  useMutation,
  useQuery,
  useQueryClient,
  type UseMutationResult,
  type UseQueryResult,
} from '@tanstack/react-query';
import { apiRequest, type RequestOptions } from '@/shared/api/apiClient';

export interface Option {
  value: string;
  label: string;
}

export interface Call extends RequestOptions {
  path: string;
}

export const useApi = <T>(path: string, enabled = true): UseQueryResult<T> =>
  useQuery({ queryKey: ['work', path], queryFn: () => apiRequest<T>(path), enabled });

export const useLookup = (kind: string, projectId?: string, enabled = true): Option[] => {
  const query =
    projectId === undefined || projectId === ''
      ? ''
      : `?projectId=${encodeURIComponent(projectId)}`;
  const items = useApi<{ id: string; name: string }[]>(`/lookups/${kind}${query}`, enabled);
  return (items.data ?? []).map((item) => ({ value: item.id, label: item.name }));
};

export function useAct(meta?: {
  silent?: boolean;
  showError?: boolean;
}): UseMutationResult<unknown, Error, Call> {
  const queries = useQueryClient();
  return useMutation({
    ...(meta && { meta }),
    mutationFn: ({ path, ...options }: Call) => apiRequest<unknown>(path, options),
    onSuccess: () => queries.invalidateQueries(),
  });
}

export const today = (): string => new Date().toLocaleDateString('en-CA');

export const hours = (minutes: number): string => `${String(Number((minutes / 60).toFixed(2)))} h`;
