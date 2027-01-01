import { Stack, TextField } from '@mui/material';
import type { OfficeInput } from '@/features/offices/officesApi';
import { OfficeMessages } from '@/shared/constants/officeMessages';

interface FieldsProps {
  values: OfficeInput;
  isExisting: boolean;
  hasStaff: boolean;
  change: (patch: Partial<OfficeInput>) => void;
}

function TimeZoneField({ values, hasStaff, change }: FieldsProps): React.JSX.Element {
  // The current value is added in case the browser spells it differently from the server.
  const zones = [...new Set([values.timeZoneId, ...Intl.supportedValuesOf('timeZone')])].sort();
  return (
    <TextField
      select
      label={OfficeMessages.timeZone}
      value={values.timeZoneId}
      disabled={hasStaff}
      helperText={hasStaff ? OfficeMessages.timeZoneLocked : undefined}
      slotProps={{ select: { native: true } }}
      onChange={(event) => {
        change({ timeZoneId: event.target.value });
      }}
    >
      {zones.map((zone) => (
        <option key={zone} value={zone}>
          {zone}
        </option>
      ))}
    </TextField>
  );
}

export function OfficeFields(props: FieldsProps): React.JSX.Element {
  const { values, change } = props;
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <TextField
        label={OfficeMessages.code}
        slotProps={{ htmlInput: { maxLength: 20 } }}
        required
        disabled={props.isExisting}
        helperText={OfficeMessages.codeHelp}
        value={values.code}
        onChange={(event) => {
          change({ code: event.target.value });
        }}
      />
      <TextField
        label={OfficeMessages.name}
        slotProps={{ htmlInput: { maxLength: 60 } }}
        required
        value={values.name}
        onChange={(event) => {
          change({ name: event.target.value });
        }}
      />
      <TimeZoneField {...props} />
    </Stack>
  );
}
