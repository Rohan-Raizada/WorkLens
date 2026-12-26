import { Alert, Button, Stack } from '@mui/material';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  copyHolidays,
  getOfficeWeekOffs,
  listHolidays,
  type Calendar,
  type Holiday,
} from '@/features/holidays/holidaysApi';
import { HolidaysTable } from '@/features/holidays/HolidaysTable';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { CalendarMessages } from '@/shared/constants/calendarMessages';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor } from '@/shared/constants/messages';
import { DEFAULT_WEEK_OFFS, type WeekOffRule } from '@/shared/weekOffs';

function Empty({ calendar }: { calendar: Calendar }): React.JSX.Element {
  const queries = useQueryClient();
  const copy = useMutation({
    mutationFn: async () => {
      await copyHolidays(calendar);
      await queries.invalidateQueries();
    },
  });
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      <Alert severity="info">{CalendarMessages.noHolidays}</Alert>
      {copy.isError && <Alert severity="error">{errorMessageFor(errorCodeOf(copy.error))}</Alert>}
      <Button
        variant="outlined"
        loading={copy.isPending}
        onClick={() => {
          copy.mutate();
        }}
      >
        {CalendarMessages.copyFrom(calendar.year - 1)}
      </Button>
    </Stack>
  );
}

/** The week-off rules in force for an office on a given date. */
function useRulesOn(officeId: string): (date: string) => WeekOffRule[] {
  const weekOffs = useQuery({
    queryKey: ['weekOffs', officeId],
    queryFn: () => getOfficeWeekOffs(officeId),
  });
  const sets = weekOffs.data?.sets ?? [];
  return (date) =>
    sets.filter((set) => set.effectiveFrom <= date).at(-1)?.rules ?? DEFAULT_WEEK_OFFS;
}

export function HolidayList(props: {
  calendar: Calendar;
  onEdit: (holiday: Holiday) => void;
  onDelete: (holiday: Holiday) => void;
}): React.JSX.Element {
  const { calendar } = props;
  const rulesOn = useRulesOn(calendar.officeId);
  const holidays = useQuery({
    queryKey: ['holidays', calendar],
    queryFn: () => listHolidays(calendar),
  });
  if (holidays.isError) return <LoadFailed onRetry={() => void holidays.refetch()} />;
  if (holidays.data === undefined) return <FullPageSpinner />;
  if (holidays.data.length === 0) return <Empty calendar={calendar} />;
  return (
    <HolidaysTable
      holidays={holidays.data}
      rulesOn={rulesOn}
      onEdit={props.onEdit}
      onDelete={props.onDelete}
    />
  );
}
