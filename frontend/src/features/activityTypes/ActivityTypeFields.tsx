import { Stack, TextField } from '@mui/material';
import { ActivityChoiceFields } from '@/features/activityTypes/ActivityChoiceFields';
import { ActivityFlagFields } from '@/features/activityTypes/ActivityFlagFields';
import { CODE_PATTERN, type FieldsProps } from '@/features/activityTypes/activityTypeForm';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

type Props = FieldsProps & { isExisting: boolean };

function CodeField({ values, isExisting, change }: Props): React.JSX.Element {
  const isWrong = values.code !== '' && !CODE_PATTERN.test(values.code);
  return (
    <TextField
      label={ActivityTypeMessages.code}
      required
      disabled={isExisting}
      error={isWrong}
      helperText={isWrong ? ActivityTypeMessages.codeInvalid : ActivityTypeMessages.codeHelp}
      value={values.code}
      onChange={(event) => {
        change({ code: event.target.value.toUpperCase() });
      }}
    />
  );
}

function DurationField({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <TextField
      label={ActivityTypeMessages.duration}
      type="number"
      helperText={ActivityTypeMessages.durationHelp}
      value={values.defaultDurationMinutes ?? ''}
      onChange={(event) => {
        const text = event.target.value;
        change({ defaultDurationMinutes: text === '' ? null : Number(text) });
      }}
    />
  );
}

export function ActivityTypeFields(props: Props): React.JSX.Element {
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <CodeField {...props} />
      <TextField
        label={ActivityTypeMessages.name}
        slotProps={{ htmlInput: { maxLength: 60 } }}
        required
        value={props.values.name}
        onChange={(event) => {
          props.change({ name: event.target.value });
        }}
      />
      <ActivityChoiceFields {...props} />
      <ActivityFlagFields {...props} />
      <DurationField {...props} />
    </Stack>
  );
}
