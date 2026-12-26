import { Chip, Stack, Typography } from '@mui/material';
import { ActButton, AskButton, DataTable, Loaded, Page, toBody, useApi, useLookup } from './kit';

interface Leave {
  id: string;
  employeeName: string;
  typeName: string;
  fromDate: string;
  toDate: string;
  days: number;
  reason: string | null;
  status: string;
  comment: string | null;
}

interface Balance {
  leaveTypeId: string;
  typeName: string;
  allowed: number;
  used: number;
  available: number;
}

interface CompOff {
  id: string;
  employeeName: string;
  workedDate: string;
  days: number;
  reason: string;
  status: string;
}

function Apply(): React.JSX.Element {
  const types = useLookup('leaveTypes');
  return (
    <AskButton
      label="Apply for leave"
      variant="contained"
      fields={[
        {
          name: 'leaveTypeId',
          label: 'Leave type',
          type: 'select',
          options: types,
          required: true,
        },
        { name: 'fromDate', label: 'From', type: 'date', required: true },
        { name: 'toDate', label: 'To', type: 'date', required: true },
        {
          name: 'halfDay',
          label: 'Half day',
          type: 'select',
          options: [{ value: 'true', label: 'Yes' }],
        },
        { name: 'reason', label: 'Reason', type: 'multiline' },
      ]}
      call={(values) => ({
        path: '/leave',
        method: 'POST',
        body: { ...toBody(values), halfDay: values['halfDay'] === 'true' },
      })}
    />
  );
}

function Decide({ path }: { path: string }): React.JSX.Element {
  return (
    <>
      <ActButton label="Approve" call={{ path, method: 'POST', body: { approve: true } }} />
      <AskButton
        label="Reject"
        fields={[{ name: 'comment', label: 'Reason', required: true }]}
        call={(values) => ({
          path,
          method: 'POST',
          body: { approve: false, comment: values['comment'] },
        })}
      />
    </>
  );
}

function Requests({ team }: { team: boolean }): React.JSX.Element {
  const leave = useApi<Leave[]>(team ? '/leave/team' : '/leave');
  return (
    <Loaded query={leave}>
      {(rows) => (
        <DataTable
          label={team ? 'Team leave' : 'My leave'}
          rows={rows}
          columns={[
            ...(team
              ? [
                  ['Employee', (row: Leave) => row.employeeName] as [
                    string,
                    (row: Leave) => React.ReactNode,
                  ],
                ]
              : []),
            ['Type', (row) => row.typeName],
            ['Dates', (row) => `${row.fromDate} to ${row.toDate}`],
            ['Days', (row) => row.days],
            ['Reason', (row) => row.reason],
            ['Status', (row) => <Chip size="small" label={row.status} />],
            ['Comment', (row) => row.comment],
          ]}
          actions={(row) => {
            if (team)
              return row.status === 'PENDING' && <Decide path={`/leave/${row.id}/decision`} />;
            return (
              (row.status === 'PENDING' || row.status === 'APPROVED') && (
                <ActButton
                  label="Cancel"
                  call={{ path: `/leave/${row.id}/cancel`, method: 'POST' }}
                />
              )
            );
          }}
        />
      )}
    </Loaded>
  );
}

function CompOffs({ team }: { team: boolean }): React.JSX.Element {
  const credits = useApi<CompOff[]>(team ? '/leave/compoff/team' : '/leave/compoff');
  return (
    <Loaded query={credits}>
      {(rows) => (
        <DataTable
          label={team ? 'Team comp-off' : 'My comp-off'}
          rows={rows}
          columns={[
            ['Employee', (row) => row.employeeName],
            ['Worked on', (row) => row.workedDate],
            ['Days', (row) => row.days],
            ['Reason', (row) => row.reason],
            ['Status', (row) => <Chip size="small" label={row.status} />],
          ]}
          {...(team
            ? {
                actions: (row: CompOff) =>
                  row.status === 'PENDING' && <Decide path={`/leave/compoff/${row.id}/decision`} />,
              }
            : {})}
        />
      )}
    </Loaded>
  );
}

export function LeavePage({ canApprove }: { canApprove: boolean }): React.JSX.Element {
  const balances = useApi<Balance[]>('/leave/balances');
  const compOff = (
    <AskButton
      label="Request comp-off"
      variant="outlined"
      fields={[
        { name: 'workedDate', label: 'Off day you worked', type: 'date', required: true },
        {
          name: 'days',
          label: 'Days',
          type: 'select',
          options: [
            { value: '1', label: '1' },
            { value: '0.5', label: '0.5' },
          ],
          required: true,
        },
        { name: 'reason', label: 'Reason', type: 'multiline', required: true },
      ]}
      call={(values) => ({ path: '/leave/compoff', method: 'POST', body: toBody(values) })}
    />
  );
  return (
    <Page
      title="Leave"
      actions={
        <>
          {compOff}
          <Apply />
        </>
      }
    >
      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
        {balances.data?.map((entry) => (
          <Chip
            key={entry.leaveTypeId}
            variant="outlined"
            label={`${entry.typeName}: ${entry.available} of ${entry.allowed} left`}
          />
        ))}
      </Stack>
      <Typography variant="h6">My requests</Typography>
      <Requests team={false} />
      <Typography variant="h6">My comp-off</Typography>
      <CompOffs team={false} />
      {canApprove && (
        <>
          <Typography variant="h6">Team requests</Typography>
          <Requests team />
          <Typography variant="h6">Team comp-off</Typography>
          <CompOffs team />
        </>
      )}
    </Page>
  );
}
