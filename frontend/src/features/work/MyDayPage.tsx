import { Alert, Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { hours, today, useApi, useLookup } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
import { ActButton, AskButton, Loaded, Page, toBody } from './kit';
import { LogDialog, type Log } from './LogDialog';
import type { LogRange } from './logs';
import { WeekGrid } from './WeekGrid';

const columns: Column<Log>[] = [
  ['Project', (log) => log.projectName || 'Company events'],
  ['Task', (log) => log.taskKey ?? '—'],
  ['Activity', (log) => log.activityName],
  ['Time', (log) => hours(log.minutes)],
  ['Note', (log) => log.note],
];

function Day(props: { range: LogRange; onEdit: (log: Log) => void }): React.JSX.Element {
  const actions = (log: Log): React.ReactNode =>
    log.eventId === null && <LogActions log={log} onEdit={props.onEdit} />;
  return (
    <>
      <Totals range={props.range} />
      <DataTable label="Work logs" rows={props.range.logs} columns={columns} actions={actions} />
    </>
  );
}

function LogActions(props: { log: Log; onEdit: (log: Log) => void }): React.JSX.Element {
  return (
    <>
      <Button
        size="small"
        onClick={() => {
          props.onEdit(props.log);
        }}
      >
        Edit
      </Button>
      <ActButton label="Delete" call={{ path: `/worklogs/${props.log.id}`, method: 'DELETE' }} />
    </>
  );
}

function Totals({ range }: { range: LogRange }): React.JSX.Element {
  const day = range.days[0];
  const logged = day?.loggedMinutes ?? 0;
  return (
    <>
      <Typography>
        {`Logged ${hours(logged)} of ${hours(day?.expectedMinutes ?? 0)} expected`}
      </Typography>
      {logged > range.warningMinutes && (
        <Alert severity="warning">{`Over ${hours(range.warningMinutes)} in one day.`}</Alert>
      )}
      {day !== undefined && day.date < range.editableFrom && (
        <Alert severity="info">{`Dates before ${range.editableFrom} can no longer be changed.`}</Alert>
      )}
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

function QuickTask(): React.JSX.Element {
  const projects = useLookup('projects');
  return (
    <AskButton
      label="New task"
      fields={[
        { name: 'projectId', label: 'Project', type: 'select', options: projects, required: true },
        { name: 'title', label: 'Title', required: true },
      ]}
      call={(values) => ({ path: '/tasks', method: 'POST', body: toBody(values) })}
    />
  );
}

function Toolbar(props: {
  isWeek: boolean;
  onToggle: () => void;
  onAdd: () => void;
  canCreateTask: boolean;
}): React.JSX.Element {
  return (
    <>
      {props.canCreateTask && <QuickTask />}
      <Button onClick={props.onToggle}>{props.isWeek ? 'Day view' : 'Week view'}</Button>
      <Button variant="contained" onClick={props.onAdd}>
        Log work
      </Button>
    </>
  );
}

function DayView(props: { date: string; onEdit: (log: Log) => void }): React.JSX.Element {
  const day = useApi<LogRange>(`/worklogs?from=${props.date}`, props.date !== '');
  return <Loaded query={day}>{(range) => <Day range={range} onEdit={props.onEdit} />}</Loaded>;
}

function Editor(props: {
  date: string;
  editing: Log | 'new' | null;
  onClose: () => void;
}): React.JSX.Element | null {
  const { editing } = props;
  if (editing === null) return null;
  const log = editing === 'new' ? {} : { log: editing };
  return <LogDialog date={props.date} {...log} onClose={props.onClose} />;
}

function Entries(props: {
  date: string;
  isWeek: boolean;
  onEdit: (log: Log) => void;
}): React.JSX.Element {
  if (props.isWeek && props.date !== '') return <WeekGrid date={props.date} />;
  return <DayView date={props.date} onEdit={props.onEdit} />;
}

export function MyDayPage({ canCreateTask }: { canCreateTask: boolean }): React.JSX.Element {
  const [date, setDate] = useState(today());
  const [isWeek, setIsWeek] = useState(false);
  const [editing, setEditing] = useState<Log | 'new' | null>(null);
  const toolbar = (
    <Toolbar
      isWeek={isWeek}
      canCreateTask={canCreateTask}
      onToggle={() => {
        setIsWeek(!isWeek);
      }}
      onAdd={() => {
        setEditing('new');
      }}
    />
  );
  return (
    <Page title="My Day" actions={toolbar}>
      <DatePick value={date} onChange={setDate} />
      <Entries date={date} isWeek={isWeek} onEdit={setEditing} />
      <Editor
        date={date}
        editing={editing}
        onClose={() => {
          setEditing(null);
        }}
      />
    </Page>
  );
}
