import { Stack, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { CalendarMessages } from '@/shared/constants/calendarMessages';
import { OCCURRENCES, WEEK_DAYS, type WeekOffRule } from '@/shared/weekOffs';

interface DaysProps {
  rules: WeekOffRule[];
  onChange: (rules: WeekOffRule[]) => void;
}

/** The rules with one day replaced; a day with no occurrences is a working day. */
const withDay = (rules: WeekOffRule[], day: string, occurrences: number[]): WeekOffRule[] => [
  ...rules.filter((rule) => rule.day !== day),
  ...(occurrences.length === 0 ? [] : [{ day, occurrences }]),
];

function Day({ day, rules, onChange }: DaysProps & { day: string }): React.JSX.Element {
  const chosen = rules.find((rule) => rule.day === day)?.occurrences ?? [];
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
      <Typography sx={{ width: 100 }}>{day}</Typography>
      <ToggleButtonGroup
        size="small"
        value={chosen}
        onChange={(_event, occurrences: number[]) => {
          onChange(withDay(rules, day, occurrences));
        }}
      >
        {OCCURRENCES.map((value) => (
          <ToggleButton
            key={value}
            value={value}
            aria-label={`${day} ${CalendarMessages.ordinals[value - 1] ?? ''}`}
          >
            {CalendarMessages.ordinals[value - 1]}
          </ToggleButton>
        ))}
      </ToggleButtonGroup>
    </Stack>
  );
}

export function WeekOffDays(props: DaysProps): React.JSX.Element {
  return (
    <Stack spacing={1}>
      {WEEK_DAYS.map((day) => (
        <Day key={day} day={day} {...props} />
      ))}
    </Stack>
  );
}
