import { SETTING_GROUPS, type NumberRange } from '@/features/settings/settingFields';
import { SettingMessages } from '@/shared/constants/settingMessages';

export type SettingValues = Record<string, string>;

const REQUIRED_KINDS = 3;

const isInRange = (text: string, { min, max, step }: NumberRange): boolean => {
  const value = Number(text);
  return text !== '' && value >= min && value <= max && value % step === 0;
};

/** One message per wrong field, shown under it. */
export function fieldErrors(values: SettingValues): SettingValues {
  const errors: SettingValues = {};
  for (const { key, range } of SETTING_GROUPS.flatMap((group) => group.fields)) {
    if (range && !isInRange(values[key] ?? '', range)) errors[key] = SettingMessages.invalid;
  }
  if (Number(values['worklog.dailyHourWarning']) > Number(values['worklog.dailyHourLimit'])) {
    errors['worklog.dailyHourWarning'] = SettingMessages.warningAboveLimit;
  }
  return errors;
}

export function hasTooFewKinds(values: SettingValues): boolean {
  const kinds = ['Upper', 'Lower', 'Digit', 'Symbol'];
  const required = kinds.filter((kind) => values[`security.password.require${kind}`] === 'true');
  return required.length < REQUIRED_KINDS;
}
