import { SettingMessages } from '@/shared/constants/settingMessages';

export type SettingKey = keyof typeof SettingMessages.labels;

export interface NumberRange {
  min: number;
  max: number;
  step: number;
}

/** A field without a range is an on/off switch. The server checks the same ranges. */
export interface SettingField {
  key: SettingKey;
  range?: NumberRange;
}

const whole = (min: number, max: number): NumberRange => ({ min, max, step: 1 });

export const SETTING_GROUPS: { title: string; fields: SettingField[] }[] = [
  {
    title: SettingMessages.groups.workLogs,
    fields: [
      { key: 'worklog.dailyHourLimit', range: { min: 1, max: 24, step: 0.25 } },
      { key: 'worklog.dailyHourWarning', range: { min: 0.25, max: 24, step: 0.25 } },
      { key: 'worklog.editWindowDays', range: whole(0, 90) },
      { key: 'task.selfAssignEnabled' },
    ],
  },
  {
    title: SettingMessages.groups.blockers,
    fields: [{ key: 'blocker.escalationWorkingDays', range: whole(1, 30) }],
  },
  {
    title: SettingMessages.groups.passwords,
    fields: [
      { key: 'security.password.minLength', range: whole(8, 64) },
      { key: 'security.password.requireUpper' },
      { key: 'security.password.requireLower' },
      { key: 'security.password.requireDigit' },
      { key: 'security.password.requireSymbol' },
    ],
  },
];
