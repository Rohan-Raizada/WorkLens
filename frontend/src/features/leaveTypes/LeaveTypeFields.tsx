import { Checkbox, FormControlLabel, MenuItem, Stack, TextField } from '@mui/material';
import { LeaveNumberFields } from '@/features/leaveTypes/LeaveNumberFields';
import { behaviorPatch, type FieldsProps } from '@/features/leaveTypes/leaveTypeForm';
import type { Behavior, LeaveTypeFlags } from '@/features/leaveTypes/leaveTypesApi';
import { LeaveTypeMessages, ReferenceMessages } from '@/shared/constants/referenceMessages';

const FLAGS: (keyof LeaveTypeFlags)[] = [
  'requiresApproval',
  'deductsFromBalance',
  'allowHalfDay',
  'allowNegativeBalance',
];

const isForced = (flag: keyof LeaveTypeFlags, behavior: Behavior): boolean =>
  (behavior === 'Informational' && flag !== 'allowHalfDay') ||
  (behavior === 'CompOff' && flag === 'deductsFromBalance');

function Flags({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <Stack>
      {FLAGS.map((flag) => (
        <FormControlLabel
          key={flag}
          label={LeaveTypeMessages[flag]}
          disabled={isForced(flag, values.behavior)}
          control={
            <Checkbox
              checked={values[flag]}
              onChange={(event) => {
                change({ [flag]: event.target.checked });
              }}
            />
          }
        />
      ))}
    </Stack>
  );
}

function Identity(props: FieldsProps & { isExisting: boolean }): React.JSX.Element {
  const { values, change } = props;
  return (
    <>
      <TextField
        label={ReferenceMessages.code}
        required
        disabled={props.isExisting}
        helperText={ReferenceMessages.codeHelp}
        value={values.code}
        onChange={(event) => {
          change({ code: event.target.value.toUpperCase() });
        }}
      />
      <TextField
        label={ReferenceMessages.name}
        slotProps={{ htmlInput: { maxLength: 60 } }}
        required
        value={values.name}
        onChange={(event) => {
          change({ name: event.target.value });
        }}
      />
    </>
  );
}

function BehaviorField({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <TextField
      select
      label={LeaveTypeMessages.behavior}
      value={values.behavior}
      onChange={(event) => {
        change(behaviorPatch(event.target.value as Behavior));
      }}
    >
      {Object.entries(LeaveTypeMessages.behaviors).map(([value, label]) => (
        <MenuItem key={value} value={value}>
          {label}
        </MenuItem>
      ))}
    </TextField>
  );
}

export function LeaveTypeFields(props: FieldsProps & { isExisting: boolean }): React.JSX.Element {
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <Identity {...props} />
      <BehaviorField {...props} />
      <Flags {...props} />
      <LeaveNumberFields {...props} />
    </Stack>
  );
}
