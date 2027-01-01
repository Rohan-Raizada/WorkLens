/** A day of the week and the occurrences in a month that are off. */
export interface WeekOffRule {
  day: string;
  occurrences: number[];
}

export const WEEK_DAYS = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
] as const;

export const OCCURRENCES = [1, 2, 3, 4, 5];

/** What applies to an office that has not set its own week-offs. */
export const DEFAULT_WEEK_OFFS: WeekOffRule[] = [
  { day: 'Saturday', occurrences: OCCURRENCES },
  { day: 'Sunday', occurrences: OCCURRENCES },
];

const DAY_MS = 86_400_000;

export const addDays = (date: string, days: number): string =>
  new Date(Date.parse(date) + days * DAY_MS).toISOString().slice(0, 10);

/** The name of the day a yyyy-mm-dd date falls on. */
export const dayName = (date: string): string =>
  WEEK_DAYS[(new Date(date).getUTCDay() + 6) % 7] ?? '';

export function isWeekOff(rules: WeekOffRule[], date: string): boolean {
  const occurrence = Math.ceil(Number(date.slice(8)) / 7);
  const day = dayName(date);
  return rules.some((rule) => rule.day === day && rule.occurrences.includes(occurrence));
}

export function mondayOf(date: string): string {
  return addDays(date, -((new Date(date).getUTCDay() + 6) % 7));
}
