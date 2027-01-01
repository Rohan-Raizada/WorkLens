import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface Setting {
  key: string;
  value: string;
  version: string;
}

export const listSettings = (): Promise<Setting[]> => apiRequest(ApiRoutes.Settings);

export const saveSettings = (changes: Setting[]): Promise<Setting[]> =>
  apiRequest(ApiRoutes.Settings, { method: 'PUT', body: changes });
