import { useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { useState } from 'react';
import { fieldErrors, hasTooFewKinds, type SettingValues } from '@/features/settings/settingRules';
import { saveSettings, type Setting } from '@/features/settings/settingsApi';

export interface SettingsForm {
  values: SettingValues;
  errors: SettingValues;
  isDirty: boolean;
  isTooWeak: boolean;
  canSave: boolean;
  change: (key: string, value: string) => void;
  discard: () => void;
  save: UseMutationResult<void, Error, void>;
}

const changesIn = (saved: Setting[], edits: SettingValues): Setting[] =>
  saved.flatMap(({ key, value, version }) => {
    const edited = edits[key];
    return edited === undefined || edited === value ? [] : [{ key, value: edited, version }];
  });

const valuesOf = (saved: Setting[], edits: SettingValues): SettingValues => ({
  ...Object.fromEntries(saved.map(({ key, value }) => [key, value])),
  ...edits,
});

/** The settings page says "saved" itself. */
const OWN_MESSAGE = { silent: true };

export function useSettingsForm(saved: Setting[]): SettingsForm {
  const [edits, setEdits] = useState<SettingValues>({});
  const queries = useQueryClient();
  const [changes, values] = [changesIn(saved, edits), valuesOf(saved, edits)];
  const errors = fieldErrors(values);
  const isTooWeak = hasTooFewKinds(values);
  const save = useMutation({
    meta: OWN_MESSAGE,
    mutationFn: async () => {
      queries.setQueryData(['settings'], await saveSettings(changes));
      setEdits({});
    },
  });
  return {
    values,
    errors,
    isTooWeak,
    isDirty: changes.length > 0,
    canSave: changes.length > 0 && Object.keys(errors).length === 0 && !isTooWeak,
    change: (key, value) => {
      save.reset();
      setEdits((previous) => ({ ...previous, [key]: value }));
    },
    discard: () => {
      save.reset();
      setEdits({});
    },
    save,
  };
}
