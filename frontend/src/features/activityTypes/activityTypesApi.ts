import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export const BUCKETS = ['Learning', 'CompanyActivity', 'Meeting', 'Other'] as const;

export type Bucket = (typeof BUCKETS)[number];

export interface ActivityTypeInput {
  code: string;
  name: string;
  bucket: Bucket;
  defaultWorkCategoryId: string | null;
  countsAsWork: boolean;
  mandatory: boolean;
  nonBillable: boolean;
  defaultDurationMinutes: number | null;
}

export interface ActivityType extends ActivityTypeInput {
  id: string;
  isActive: boolean;
  version: string;
}

export interface CategoryOption {
  id: string;
  name: string;
  isActive: boolean;
}

const typePath = (id: string): string => `${ApiRoutes.ActivityTypes}/${encodeURIComponent(id)}`;

export const listActivityTypes = (): Promise<ActivityType[]> => apiRequest(ApiRoutes.ActivityTypes);

export const listCategoryOptions = (): Promise<CategoryOption[]> =>
  apiRequest(ApiRoutes.Categories);

export const saveActivityType = (
  type: ActivityType | null,
  input: ActivityTypeInput,
): Promise<ActivityType> =>
  type === null
    ? apiRequest(ApiRoutes.ActivityTypes, { method: 'POST', body: input })
    : apiRequest(typePath(type.id), { method: 'PUT', body: input, ifMatch: type.version });

export const setActivityTypeActive = (
  type: ActivityType,
  isActive: boolean,
): Promise<ActivityType> =>
  apiRequest(`${typePath(type.id)}/${isActive ? 'activate' : 'deactivate'}`, {
    method: 'POST',
    ifMatch: type.version,
  });
