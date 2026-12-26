import type { Log } from './LogDialog';

export interface LogDay {
  date: string;
  expectedMinutes: number;
  loggedMinutes: number;
}

export interface LogRange {
  logs: Log[];
  days: LogDay[];
  limitMinutes: number;
  warningMinutes: number;
  editableFrom: string;
}

/** A past working day with nothing logged on it. */
export const isMissing = (day: LogDay, today: string): boolean =>
  day.date < today && day.expectedMinutes > 0 && day.loggedMinutes === 0;

const shift = (date: string, days: number): string => {
  const value = new Date(`${date}T00:00:00Z`);
  value.setUTCDate(value.getUTCDate() + days);
  return value.toISOString().slice(0, 10);
};

/** Monday to Sunday of the week holding the date. */
export function weekOf(date: string): { from: string; to: string } {
  const weekday = new Date(`${date}T00:00:00Z`).getUTCDay();
  const from = shift(date, -((weekday + 6) % 7));
  return { from, to: shift(from, 6) };
}

export const rowKey = (log: Log): string =>
  [log.projectId, log.taskId, log.activityTypeId].join('|');
