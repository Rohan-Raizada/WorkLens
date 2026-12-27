import { CheckCircleOutlined, EventBusyOutlined } from '@mui/icons-material';
import { Alert, Box, Chip } from '@mui/material';
import { Link } from 'react-router';
import { AppRoutes } from '@/shared/constants/appRoutes';
import { SectionCard } from '@/shared/components/SectionCard';

const shortDay = new Intl.DateTimeFormat(undefined, {
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  timeZone: 'UTC',
});

const countOf = (days: number): string => (days === 1 ? '1 day' : `${String(days)} days`);

function DayChip({ date }: { date: string }): React.JSX.Element {
  return (
    <Chip
      component={Link}
      to={`${AppRoutes.MyDay}?date=${date}`}
      clickable
      variant="outlined"
      color="warning"
      icon={<EventBusyOutlined />}
      label={shortDay.format(new Date(`${date}T00:00:00Z`))}
    />
  );
}

/** Working days with nothing logged; each one opens that day. */
export function MissingDays({ dates }: { dates: string[] }): React.JSX.Element {
  if (dates.length === 0) {
    return (
      <Alert severity="success" icon={<CheckCircleOutlined />}>
        Your time is up to date.
      </Alert>
    );
  }
  return (
    <SectionCard
      title="Days to fill in"
      action={<Chip size="small" color="warning" label={countOf(dates.length)} />}
    >
      <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
        {dates.map((date) => (
          <DayChip key={date} date={date} />
        ))}
      </Box>
    </SectionCard>
  );
}
