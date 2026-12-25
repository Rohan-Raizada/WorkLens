import { Paper, Stack, Typography } from '@mui/material';
import { SETTING_GROUPS } from '@/features/settings/settingFields';
import { SettingInput } from '@/features/settings/SettingInput';
import type { SettingValues } from '@/features/settings/settingRules';

interface GroupsProps {
  values: SettingValues;
  errors: SettingValues;
  onChange: (key: string, value: string) => void;
}

export function SettingsGroups({ values, errors, onChange }: GroupsProps): React.JSX.Element {
  return (
    <>
      {SETTING_GROUPS.map((group) => (
        <Paper key={group.title} variant="outlined" sx={{ p: 3 }}>
          <Stack spacing={2} sx={{ maxWidth: 420 }}>
            <Typography variant="h6" component="h2">
              {group.title}
            </Typography>
            {group.fields.map((field) => (
              <SettingInput
                key={field.key}
                field={field}
                value={values[field.key] ?? ''}
                error={errors[field.key]}
                onChange={(value) => {
                  onChange(field.key, value);
                }}
              />
            ))}
          </Stack>
        </Paper>
      ))}
    </>
  );
}
