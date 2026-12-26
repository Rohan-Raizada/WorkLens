import { Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { hours, today, useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
import { ActButton, Loaded, Page } from './kit';
import { LogDialog, type Log } from './LogDialog';

interface Range {
  logs: Log[];
  days: { date: string; expectedMinutes: number; loggedMinutes: number }[];
}

const columns: Column<Log>[] = [
  ['Project', (log) => log.projectName],
  ['Task', (log) => log.taskKey ?? '—'],
  ['Activity', (log) => log.activityName],
  ['Time', (log) => hours(log.minutes)],
  ['Note', (log) => log.note],
];

function Day(props: { range: Range; onEdit: (log: Log) => void }): React.JSX.Element {
  const day = props.range.days[0];
  const actions = (log: Log): React.ReactNode => (
    <>
      <Button
        size="small"
        onClick={() => {
          props.onEdit(log);
        }}
      >
        Edit
      </Button>
      <ActButton label="Delete" call={{ path: `/worklogs/${log.id}`, method: 'DELETE' }} />
    </>
  );
  return (
    <>
      <Typography>
        {`Logged ${hours(day?.loggedMinutes ?? 0)} of ${hours(day?.expectedMinutes ?? 0)} expected`}
      </Typography>
      <DataTable label="Work logs" rows={props.range.logs} columns={columns} actions={actions} />
    </>
  );
}

function DatePick(props: { value: string; onChange: (value: string) => void }): React.JSX.Element {
  return (
    <Stack direction="row">
      <Input field={{ name: 'date', label: 'Date', type: 'date' }} {...props} />
    </Stack>
  );
}

export function MyDayPage(): React.JSX.Element {
  const [date, setDate] = useState(today());
  const [editing, setEditing] = useState<Log | 'new' | null>(null);
  const day = useApi<Range>(`/worklogs?from=${date}`, date !== '');
  const add = (
    <Button
      variant="contained"
      onClick={() => {
        setEditing('new');
      }}
    >
      Log work
    </Button>
  );
  const close = (): void => {
    setEditing(null);
  };
  return (
    <Page title="My Day" actions={add}>
      <DatePick value={date} onChange={setDate} />
      <Loaded query={day}>{(range) => <Day range={range} onEdit={setEditing} />}</Loaded>
      {editing !== null && (
        <LogDialog date={date} {...(editing === 'new' ? {} : { log: editing })} onClose={close} />
      )}
    </Page>
  );
}
