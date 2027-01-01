import { describe, expect, it } from 'vitest';
import { isMissing, weekOf, type LogDay } from './logs';

const day = (date: string, expected: number, logged: number): LogDay => ({
  date,
  expectedMinutes: expected,
  loggedMinutes: logged,
});

describe('work log helpers', () => {
  it('runs a week from Monday to Sunday', () => {
    expect(weekOf('2026-12-27')).toEqual({ from: '2026-12-21', to: '2026-12-27' });
    expect(weekOf('2026-12-28')).toEqual({ from: '2026-12-28', to: '2027-01-03' });
  });

  it('marks only past working days with no time as missing', () => {
    expect(isMissing(day('2026-12-21', 480, 0), '2026-12-22')).toBe(true);
    expect(isMissing(day('2026-12-22', 480, 0), '2026-12-22')).toBe(false);
    expect(isMissing(day('2026-12-20', 0, 0), '2026-12-22')).toBe(false);
    expect(isMissing(day('2026-12-21', 480, 60), '2026-12-22')).toBe(false);
  });
});
