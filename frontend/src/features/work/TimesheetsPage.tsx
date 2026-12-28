import { Section } from '@/shared/components/Section';
import { Chip, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { Corrections, RequestCorrection } from './Corrections';
import { hours, today, useApi } from './data';
import { Input } from './Input';
import { ActButton, Loaded, Page } from './kit';
import { TimesheetQueue, type Sheet } from './TimesheetQueue';
import { useTracksWork } from './useTracksWork';
import { ViewOnlyNote } from './ViewOnlyNote';

const dateField = { name: 'date', label: 'Any day in the week', type: 'date' as const };

function Week(props: { sheet: Sheet; date: string; readOnly: boolean }): React.JSX.Element {
  const { sheet, date, readOnly } = props;
  const canSubmit = !readOnly && (sheet.status === 'DRAFT' || sheet.status === 'REJECTED');
  return (
    <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
      <Typography>
        {`Week of ${sheet.weekStart}: ${hours(sheet.totalMinutes)} of ${hours(sheet.expectedMinutes)}`}
      </Typography>
      <Chip label={sheet.status} />
      {sheet.comment !== null && <Typography color="text.secondary">{sheet.comment}</Typography>}
      {!readOnly && sheet.status === 'APPROVED' && sheet.id !== null && (
        <RequestCorrection sheetId={sheet.id} />
      )}
      {canSubmit && (
        <ActButton
          label="Submit for approval"
          call={{ path: `/timesheets/submit?date=${date}`, method: 'POST' }}
        />
      )}
    </Stack>
  );
}

interface Rights {
  canApprove: boolean;
  canUnlock: boolean;
}

export function TimesheetsPage({ canApprove, canUnlock }: Rights): React.JSX.Element {
  const [date, setDate] = useState(today());
  const tracksWork = useTracksWork();
  const week = useApi<Sheet>(`/timesheets?date=${date}`, date !== '');
  return (
    <Page title="Timesheets">
      <ViewOnlyNote />
      <Stack direction="row">
        <Input field={dateField} value={date} onChange={setDate} />
      </Stack>
      <Loaded query={week}>
        {(sheet) => <Week sheet={sheet} date={date} readOnly={!tracksWork} />}
      </Loaded>
      {tracksWork && <Corrections isTeam={false} />}
      {canUnlock && <Corrections isTeam />}
      {canApprove && (
        <Section title="Team">
          <TimesheetQueue />
        </Section>
      )}
    </Page>
  );
}
