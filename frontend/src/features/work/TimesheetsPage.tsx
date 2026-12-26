import { Chip, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { hours, today, useApi } from './data';
import { Input } from './Input';
import { ActButton, Loaded, Page } from './kit';
import { TimesheetQueue, type Sheet } from './TimesheetQueue';

const dateField = { name: 'date', label: 'Any day in the week', type: 'date' as const };

function Week({ sheet, date }: { sheet: Sheet; date: string }): React.JSX.Element {
  const canSubmit = sheet.status === 'DRAFT' || sheet.status === 'REJECTED';
  return (
    <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
      <Typography>
        {`Week of ${sheet.weekStart}: ${hours(sheet.totalMinutes)} of ${hours(sheet.expectedMinutes)}`}
      </Typography>
      <Chip label={sheet.status} />
      {sheet.comment !== null && <Typography color="text.secondary">{sheet.comment}</Typography>}
      {canSubmit && (
        <ActButton
          label="Submit for approval"
          call={{ path: `/timesheets/submit?date=${date}`, method: 'POST' }}
        />
      )}
    </Stack>
  );
}

export function TimesheetsPage({ canApprove }: { canApprove: boolean }): React.JSX.Element {
  const [date, setDate] = useState(today());
  const week = useApi<Sheet>(`/timesheets?date=${date}`, date !== '');
  return (
    <Page title="Timesheets">
      <Stack direction="row">
        <Input field={dateField} value={date} onChange={setDate} />
      </Stack>
      <Loaded query={week}>{(sheet) => <Week sheet={sheet} date={date} />}</Loaded>
      {canApprove && (
        <>
          <Typography variant="h6">Team</Typography>
          <TimesheetQueue />
        </>
      )}
    </Page>
  );
}
