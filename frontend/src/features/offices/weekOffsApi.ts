import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';
import type { WeekOffRule } from '@/shared/weekOffs';

export interface WeekOffSchedule {
  sets: { effectiveFrom: string; rules: WeekOffRule[] }[];
  version: string;
}

const path = (officeId: string): string =>
  `${ApiRoutes.Offices}/${encodeURIComponent(officeId)}/week-offs`;

export const getWeekOffs = (officeId: string): Promise<WeekOffSchedule> =>
  apiRequest(path(officeId));

export const saveWeekOffs = (
  officeId: string,
  version: string,
  change: { effectiveFrom: string; rules: WeekOffRule[] },
): Promise<WeekOffSchedule> =>
  apiRequest(path(officeId), { method: 'PUT', body: change, ifMatch: version });
