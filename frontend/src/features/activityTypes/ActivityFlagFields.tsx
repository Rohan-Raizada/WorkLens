import { FormControlLabel, FormGroup, Switch, Typography } from '@mui/material';
import type { FieldsProps } from '@/features/activityTypes/activityTypeForm';
import { ActivityTypeMessages } from '@/shared/constants/activityTypeMessages';

function Flag(props: {
  label: string;
  checked: boolean;
  disabled?: boolean;
  onChange: (checked: boolean) => void;
}): React.JSX.Element {
  return (
    <FormControlLabel
      label={props.label}
      disabled={props.disabled ?? false}
      control={
        <Switch
          slotProps={{ input: { role: 'switch' } }}
          checked={props.checked}
          onChange={(event) => {
            props.onChange(event.target.checked);
          }}
        />
      }
    />
  );
}

function WorkFlag({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <Flag
      label={ActivityTypeMessages.countsAsWork}
      checked={values.countsAsWork}
      onChange={(countsAsWork) => {
        // Mandatory time must count as work.
        change(countsAsWork ? { countsAsWork } : { countsAsWork, mandatory: false });
      }}
    />
  );
}

export function ActivityFlagFields({ values, change }: FieldsProps): React.JSX.Element {
  return (
    <FormGroup>
      <WorkFlag values={values} change={change} />
      <Flag
        label={ActivityTypeMessages.mandatory}
        checked={values.mandatory}
        disabled={!values.countsAsWork}
        onChange={(mandatory) => {
          change({ mandatory });
        }}
      />
      <Flag
        label={ActivityTypeMessages.nonBillable}
        checked={values.nonBillable}
        onChange={(nonBillable) => {
          change({ nonBillable });
        }}
      />
      <Typography variant="caption" color="text.secondary">
        {ActivityTypeMessages.flagsNote}
      </Typography>
    </FormGroup>
  );
}
