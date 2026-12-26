import { MenuItem, Stack, TextField } from '@mui/material';
import type { Calendar, OfficeOption } from '@/features/holidays/holidaysApi';
import { CalendarMessages } from '@/shared/constants/calendarMessages';

function Choice(props: {
  label: string;
  value: string | number;
  options: { value: string | number; label: string | number }[];
  onChange: (value: string) => void;
}): React.JSX.Element {
  return (
    <TextField
      select
      size="small"
      sx={{ minWidth: 160 }}
      label={props.label}
      value={props.value}
      onChange={(event) => {
        props.onChange(event.target.value);
      }}
    >
      {props.options.map((option) => (
        <MenuItem key={option.value} value={option.value}>
          {option.label}
        </MenuItem>
      ))}
    </TextField>
  );
}

export function HolidayFilters(props: {
  offices: OfficeOption[];
  calendar: Calendar;
  onChange: (calendar: Calendar) => void;
}): React.JSX.Element {
  const { calendar, onChange } = props;
  const current = new Date().getFullYear();
  const years = [current - 1, current, current + 1, current + 2];
  return (
    <Stack direction="row" spacing={2}>
      <Choice
        label={CalendarMessages.year}
        value={calendar.year}
        options={years.map((year) => ({ value: year, label: year }))}
        onChange={(year) => {
          onChange({ ...calendar, year: Number(year) });
        }}
      />
      <Choice
        label={CalendarMessages.office}
        value={calendar.officeId}
        options={props.offices.map((office) => ({ value: office.id, label: office.name }))}
        onChange={(officeId) => {
          onChange({ ...calendar, officeId });
        }}
      />
    </Stack>
  );
}
