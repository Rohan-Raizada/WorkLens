import { Stack, TextField, Typography } from '@mui/material';
import {
  useMutation,
  useQuery,
  useQueryClient,
  type UseMutationResult,
} from '@tanstack/react-query';
import { useState } from 'react';
import type { Office } from '@/features/offices/officesApi';
import { WeekOffDays } from '@/features/offices/WeekOffDays';
import { getWeekOffs, saveWeekOffs, type WeekOffSchedule } from '@/features/offices/weekOffsApi';
import { FormDialog } from '@/shared/components/FormDialog';
import { FullPageSpinner, LoadFailed } from '@/shared/components/PageStates';
import { CalendarMessages } from '@/shared/constants/calendarMessages';
import {
  addDays,
  DEFAULT_WEEK_OFFS,
  isWeekOff,
  mondayOf,
  type WeekOffRule,
} from '@/shared/weekOffs';

const PREVIEW_DAYS = 42;
const MAX_DAYS = 3;

interface FormProps {
  office: Office;
  schedule: WeekOffSchedule;
  onClose: () => void;
}

function Preview({ from, rules }: { from: string; rules: WeekOffRule[] }): React.JSX.Element {
  const dates = Array.from({ length: PREVIEW_DAYS }, (_unused, index) => addDays(from, index));
  return (
    <Typography variant="body2" data-testid="week-off-preview">
      {CalendarMessages.daysOff(dates.filter((date) => isWeekOff(rules, date)))}
    </Typography>
  );
}

interface WeekOffFormState {
  from: string;
  setFrom: (from: string) => void;
  rules: WeekOffRule[];
  setRules: (rules: WeekOffRule[]) => void;
  save: UseMutationResult<void, Error, void>;
}

function useWeekOffForm({ office, schedule, onClose }: FormProps): WeekOffFormState {
  const [from, setFrom] = useState(() => mondayOf(new Date().toISOString().slice(0, 10)));
  const [rules, setRules] = useState(schedule.sets.at(-1)?.rules ?? DEFAULT_WEEK_OFFS);
  const queries = useQueryClient();
  const save = useMutation({
    mutationFn: async () => {
      await saveWeekOffs(office.id, schedule.version, { effectiveFrom: from, rules });
      await queries.invalidateQueries();
      onClose();
    },
  });
  return { from, setFrom, rules, setRules, save };
}

function WeekOffForm(props: FormProps): React.JSX.Element {
  const { from, setFrom, rules, setRules, save } = useWeekOffForm(props);
  return (
    <FormDialog
      title={CalendarMessages.weekOffsFor(props.office.name)}
      saveLabel={CalendarMessages.save}
      canSave={from !== '' && rules.length > 0 && rules.length <= MAX_DAYS}
      isSaving={save.isPending}
      error={save.error}
      onSave={save.mutate}
      onClose={props.onClose}
    >
      <Stack spacing={2} sx={{ pt: 1 }}>
        <TextField
          type="date"
          label={CalendarMessages.effectiveFrom}
          slotProps={{ inputLabel: { shrink: true } }}
          value={from}
          onChange={(event) => {
            setFrom(event.target.value);
          }}
        />
        <Typography variant="body2">{CalendarMessages.weekOffHelp}</Typography>
        <WeekOffDays rules={rules} onChange={setRules} />
        {from !== '' && <Preview from={from} rules={rules} />}
      </Stack>
    </FormDialog>
  );
}

export function WeekOffDialog(props: { office: Office; onClose: () => void }): React.JSX.Element {
  const { office } = props;
  const schedule = useQuery({
    queryKey: ['weekOffs', office.id],
    queryFn: () => getWeekOffs(office.id),
  });
  if (schedule.isError) return <LoadFailed onRetry={() => void schedule.refetch()} />;
  if (schedule.data === undefined) return <FullPageSpinner />;
  return <WeekOffForm office={office} schedule={schedule.data} onClose={props.onClose} />;
}
