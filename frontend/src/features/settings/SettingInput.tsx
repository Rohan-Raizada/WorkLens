import { FormControlLabel, Switch, TextField } from '@mui/material';
import type { SettingField } from '@/features/settings/settingFields';
import { SettingMessages } from '@/shared/constants/settingMessages';

interface InputProps {
  field: SettingField;
  value: string;
  error: string | undefined;
  onChange: (value: string) => void;
}

function SettingToggle({ field, value, onChange }: InputProps): React.JSX.Element {
  return (
    <FormControlLabel
      label={SettingMessages.labels[field.key]}
      control={
        <Switch
          slotProps={{ input: { role: 'switch' } }}
          checked={value === 'true'}
          onChange={(event) => {
            onChange(String(event.target.checked));
          }}
        />
      }
    />
  );
}

export function SettingInput(props: InputProps): React.JSX.Element {
  const { field, value, error, onChange } = props;
  const { range } = field;
  if (!range) return <SettingToggle {...props} />;
  return (
    <TextField
      label={SettingMessages.labels[field.key]}
      type="number"
      error={error !== undefined}
      helperText={error ?? SettingMessages.range(range.min, range.max)}
      value={value}
      onChange={(event) => {
        onChange(event.target.value);
      }}
    />
  );
}
