import { Chip, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { ActButton, AskButton, DataTable, hours, Input, Loaded, Page, today, useApi } from './kit';

interface Sheet {
  id: string | null;
  employeeName: string;
  weekStart: string;
  status: string;
  totalMinutes: number;
  expectedMinutes: number;
  comment: string | null;
}

function Queue(): React.JSX.Element {
  const queue = useApi<Sheet[]>('/timesheets/team');
  return (
    <Loaded query={queue}>
      {(rows) => (
        <DataTable
          label="Team timesheets"
          rows={rows}
          columns={[
            ['Employee', (row) => row.employeeName],
            ['Week of', (row) => row.weekStart],
            ['Logged', (row) => hours(row.totalMinutes)],
            ['Status', (row) => <Chip size="small" label={row.status} />],
          ]}
          actions={(row) => {
            const path = `/timesheets/${row.id ?? ''}`;
            if (row.status === 'APPROVED') {
              return (
                <AskButton
                  label="Unlock"
                  fields={[{ name: 'text', label: 'Reason', required: true }]}
                  call={(values) => ({ path: `${path}/unlock`, method: 'POST', body: values })}
                />
              );
            }
            return (
              <>
                <ActButton
                  label="Approve"
                  call={{ path: `${path}/decision`, method: 'POST', body: { approve: true } }}
                />
                <AskButton
                  label="Reject"
                  fields={[{ name: 'comment', label: 'Reason', required: true }]}
                  call={(values) => ({
                    path: `${path}/decision`,
                    method: 'POST',
                    body: { approve: false, comment: values['comment'] },
                  })}
                />
              </>
            );
          }}
        />
      )}
    </Loaded>
  );
}

export function TimesheetsPage({ canApprove }: { canApprove: boolean }): React.JSX.Element {
  const [date, setDate] = useState(today());
  const week = useApi<Sheet>(`/timesheets?date=${date}`, date !== '');
  return (
    <Page title="Timesheets">
      <Stack direction="row">
        <Input
          field={{ name: 'date', label: 'Any day in the week', type: 'date' }}
          value={date}
          onChange={setDate}
        />
      </Stack>
      <Loaded query={week}>
        {(sheet) => (
          <Stack
            direction="row"
            spacing={2}
            useFlexGap
            sx={{ alignItems: 'center', flexWrap: 'wrap' }}
          >
            <Typography>{`Week of ${sheet.weekStart}: ${hours(sheet.totalMinutes)} of ${hours(sheet.expectedMinutes)}`}</Typography>
            <Chip label={sheet.status} />
            {sheet.comment !== null && (
              <Typography color="text.secondary">{sheet.comment}</Typography>
            )}
            {(sheet.status === 'DRAFT' || sheet.status === 'REJECTED') && (
              <ActButton
                label="Submit for approval"
                call={{ path: `/timesheets/submit?date=${date}`, method: 'POST' }}
              />
            )}
          </Stack>
        )}
      </Loaded>
      {canApprove && (
        <>
          <Typography variant="h6">Team</Typography>
          <Queue />
        </>
      )}
    </Page>
  );
}
