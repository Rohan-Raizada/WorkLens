import { MenuItem, TextField } from '@mui/material';
import type { FieldsProps } from '@/features/leaveTypes/leaveTypeForm';
import { LeaveTypeMessages } from '@/shared/constants/referenceMessages';

const numberOf = (text: string): number | null => (text === '' ? null : Number(text));

function NumberField(props: {
  label: string;
  value: number | null;
  onChange: (value: number | null) => void;
}): React.JSX.Element {
  return (
    <TextField
      type="number"
      label={props.label}
      value={props.value ?? ''}
      onChange={(event) => {
        props.onChange(numberOf(event.target.value));
      }}
    />
  );
}

function YearField({ values, change }: FieldsProps): React.JSX.Element {
  const year = new Date().getFullYear();
  return (
    <TextField
      select
      label={LeaveTypeMessages.fromYear}
      value={values.effectiveFromYear}
      onChange={(event) => {
        change({ effectiveFromYear: Number(event.target.value) });
      }}
    >
      {[year, year + 1].map((option) => (
        <MenuItem key={option} value={option}>
          {option}
        </MenuItem>
      ))}
    </TextField>
  );
}

function Entitlement(props: FieldsProps): React.JSX.Element | null {
  if (props.values.behavior === 'CompOff') return null;
  return (
    <>
      <NumberField
        label={LeaveTypeMessages.entitlement}
        value={props.values.annualEntitlementDays}
        onChange={(annualEntitlementDays) => {
          props.change({ annualEntitlementDays });
        }}
      />
      <YearField {...props} />
    </>
  );
}

export function LeaveNumberFields(props: FieldsProps): React.JSX.Element {
  const { values, change } = props;
  return (
    <>
      <Entitlement {...props} />
      <NumberField
        label={LeaveTypeMessages.reasonAfter}
        value={values.reasonRequiredAfterDays}
        onChange={(reasonRequiredAfterDays) => {
          change({ reasonRequiredAfterDays });
        }}
      />
      <NumberField
        label={LeaveTypeMessages.carryForward}
        value={values.carryForwardDays}
        onChange={(days) => {
          change({ carryForwardDays: days ?? 0 });
        }}
      />
    </>
  );
}
