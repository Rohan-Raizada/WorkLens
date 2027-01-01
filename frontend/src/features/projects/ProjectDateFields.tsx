import { Stack, TextField } from '@mui/material';
import type { FieldsProps } from '@/features/projects/projectForm';
import { ProjectMessages } from '@/shared/constants/projectMessages';

function DateField(props: {
  label: string;
  value: string | null;
  required?: boolean;
  onChange: (value: string | null) => void;
}): React.JSX.Element {
  return (
    <TextField
      type="date"
      fullWidth
      label={props.label}
      required={props.required ?? false}
      slotProps={{ inputLabel: { shrink: true } }}
      value={props.value ?? ''}
      onChange={(event) => {
        props.onChange(event.target.value || null);
      }}
    />
  );
}

export function ProjectDateFields({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <Stack direction="row" spacing={2}>
      <DateField
        label={ProjectMessages.startDate}
        required
        value={values.startDate}
        onChange={(startDate) => {
          change({ startDate });
        }}
      />
      <DateField
        label={ProjectMessages.endDate}
        value={values.endDate}
        onChange={(endDate) => {
          change({ endDate });
        }}
      />
    </Stack>
  );
}
