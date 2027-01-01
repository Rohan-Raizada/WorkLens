import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';
import type { CalendarMessages } from '@/shared/constants/calendarMessages';
import type { WeekOffRule } from '@/shared/weekOffs';

export type HolidayKind = keyof typeof CalendarMessages.kinds;

export interface HolidayInput {
  officeId: string;
  year: number;
  date: string;
  name: string;
  kind: HolidayKind;
}

export interface Holiday {
  id: string;
  officeId: string;
  date: string;
  name: string;
  kind: HolidayKind;
  version: string;
}

export interface OfficeOption {
  id: string;
  name: string;
  isActive: boolean;
}

export interface Calendar {
  officeId: string;
  year: number;
}

const holidayPath = (id: string): string => `${ApiRoutes.Holidays}/${encodeURIComponent(id)}`;

export const listOfficeOptions = (): Promise<OfficeOption[]> => apiRequest(ApiRoutes.Offices);

export const getOfficeWeekOffs = (
  officeId: string,
): Promise<{ sets: { effectiveFrom: string; rules: WeekOffRule[] }[] }> =>
  apiRequest(`${ApiRoutes.Offices}/${encodeURIComponent(officeId)}/week-offs`);

export const listHolidays = ({ officeId, year }: Calendar): Promise<Holiday[]> =>
  apiRequest(
    `${ApiRoutes.Holidays}?officeId=${encodeURIComponent(officeId)}&year=${year.toString()}`,
  );

export const saveHoliday = (holiday: Holiday | null, input: HolidayInput): Promise<Holiday> =>
  holiday === null
    ? apiRequest(ApiRoutes.Holidays, { method: 'POST', body: input })
    : apiRequest(holidayPath(holiday.id), {
        method: 'PUT',
        body: input,
        ifMatch: holiday.version,
      });

export const deleteHoliday = (holiday: Holiday): Promise<void> =>
  apiRequest(holidayPath(holiday.id), { method: 'DELETE', ifMatch: holiday.version });

export const copyHolidays = ({ officeId, year }: Calendar): Promise<unknown> =>
  apiRequest(`${ApiRoutes.Holidays}/copy`, {
    method: 'POST',
    body: { officeId, fromYear: year - 1, toYear: year },
  });
