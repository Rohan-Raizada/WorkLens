import { MenuItem, Stack, TextField } from '@mui/material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import {
  saveHoliday,
  type Calendar,
  type Holiday,
  type HolidayInput,
  type HolidayKind,
} from '@/features/holidays/holidaysApi';
import { FormDialog } from '@/shared/components/FormDialog';
import { CalendarMessages } from '@/shared/constants/calendarMessages';

interface FieldsProps {
  values: HolidayInput;
  onChange: (values: HolidayInput) => void;
}

function KindField({ values, onChange }: FieldsProps): React.JSX.Element {
  return (
    <TextField
      select
      label={CalendarMessages.kind}
      value={values.kind}
      onChange={(event) => {
        onChange({ ...values, kind: event.target.value as HolidayKind });
      }}
    >
      {Object.entries(CalendarMessages.kinds).map(([value, label]) => (
        <MenuItem key={value} value={value}>
          {label}
        </MenuItem>
      ))}
    </TextField>
  );
}

function Fields({ values, onChange }: FieldsProps): React.JSX.Element {
  return (
    <Stack spacing={2} sx={{ pt: 1 }}>
      <TextField
        type="date"
        label={CalendarMessages.date}
        required
        slotProps={{ inputLabel: { shrink: true } }}
        value={values.date}
        onChange={(event) => {
          onChange({ ...values, date: event.target.value });
        }}
      />
      <TextField
        label={CalendarMessages.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
        required
        value={values.name}
        onChange={(event) => {
          onChange({ ...values, name: event.target.value });
        }}
      />
      <KindField values={values} onChange={onChange} />
    </Stack>
  );
}

const initialValues = (calendar: Calendar, holiday: Holiday | null): HolidayInput => ({
  ...calendar,
  date: holiday?.date ?? '',
  name: holiday?.name ?? '',
  kind: holiday?.kind ?? 'Public',
});

export function HolidayDialog(props: {
  calendar: Calendar;
  holiday: Holiday | null;
  onClose: () => void;
}): React.JSX.Element {
  const { holiday, onClose } = props;
  const [values, setValues] = useState(() => initialValues(props.calendar, holiday));
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveHoliday(holiday, values);
      await queries.invalidateQueries();
      onClose();
    },
  });
  return (
    <FormDialog
      title={holiday === null ? CalendarMessages.addHoliday : holiday.name}
      saveLabel={CalendarMessages.save}
      canSave={values.date !== '' && values.name.trim().length > 1}
      isSaving={save.isPending}
      error={save.error}
      onSave={save.mutate}
      onClose={onClose}
    >
      <Fields values={values} onChange={setValues} />
    </FormDialog>
  );
}
