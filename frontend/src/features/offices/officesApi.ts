import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface Office {
  id: string;
  code: string;
  name: string;
  timeZoneId: string;
  isActive: boolean;
  staffCount: number;
  version: string;
}

export type OfficeInput = Pick<Office, 'code' | 'name' | 'timeZoneId'>;

const officePath = (id: string): string => `${ApiRoutes.Offices}/${encodeURIComponent(id)}`;

export const listOffices = (): Promise<Office[]> => apiRequest(ApiRoutes.Offices);

/** Creates when no office is given, otherwise replaces the version that was read. */
export const saveOffice = (office: Office | null, input: OfficeInput): Promise<Office> =>
  office === null
    ? apiRequest(ApiRoutes.Offices, { method: 'POST', body: input })
    : apiRequest(officePath(office.id), { method: 'PUT', body: input, ifMatch: office.version });

export const deactivateOffice = (office: Office): Promise<undefined> =>
  apiRequest(`${officePath(office.id)}/deactivate`, { method: 'POST', ifMatch: office.version });
