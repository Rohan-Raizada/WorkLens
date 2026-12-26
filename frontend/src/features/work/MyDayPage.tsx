import { Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import {
  ActButton,
  DataTable,
  EntityDialog,
  hours,
  Input,
  Loaded,
  Page,
  today,
  toBody,
  useApi,
  useLookup,
  type Field,
} from './kit';

interface Log {
  id: string;
  workDate: string;
  projectId: string;
  projectName: string;
  taskId: string | null;
  taskKey: string | null;
  activityTypeId: string;
  activityName: string;
  minutes: number;
  note: string | null;
}

interface Range {
  logs: Log[];
  days: { date: string; expectedMinutes: number; loggedMinutes: number }[];
}

function LogDialog(props: { date: string; log?: Log; onClose: () => void }): React.JSX.Element {
  const { log } = props;
  const [projectId, setProjectId] = useState(log?.projectId ?? '');
  const projects = useLookup('projects');
  const tasks = useLookup('tasks', projectId, projectId !== '');
  const activities = useLookup('activityTypes');
  const fields: Field[] = [
    { name: 'workDate', label: 'Date', type: 'date', required: true },
    { name: 'projectId', label: 'Project', type: 'select', options: projects, required: true },
    { name: 'taskId', label: 'Task', type: 'select', options: tasks },
    {
      name: 'activityTypeId',
      label: 'Activity',
      type: 'select',
      options: activities,
      required: true,
    },
    { name: 'minutes', label: 'Minutes', type: 'number', required: true },
    { name: 'note', label: 'Note', type: 'multiline' },
  ];
  return (
    <EntityDialog
      title={log ? 'Edit work log' : 'Log work'}
      fields={fields}
      initial={
        log
          ? {
              workDate: log.workDate,
              projectId: log.projectId,
              taskId: log.taskId ?? '',
              activityTypeId: log.activityTypeId,
              minutes: String(log.minutes),
              note: log.note ?? '',
            }
          : { workDate: props.date }
      }
      onChange={(values) => setProjectId(values['projectId'] ?? '')}
      call={(values) => ({
        path: log ? `/worklogs/${log.id}` : '/worklogs',
        method: log ? 'PUT' : 'POST',
        body: toBody(values),
      })}
      onClose={props.onClose}
    />
  );
}

export function MyDayPage(): React.JSX.Element {
  const [date, setDate] = useState(today());
  const [editing, setEditing] = useState<Log | 'new' | null>(null);
  const day = useApi<Range>(`/worklogs?from=${date}`, date !== '');
  return (
    <Page
      title="My Day"
      actions={
        <Button variant="contained" onClick={() => setEditing('new')}>
          Log work
        </Button>
      }
    >
      <Stack direction="row">
        <Input
          field={{ name: 'date', label: 'Date', type: 'date' }}
          value={date}
          onChange={setDate}
        />
      </Stack>
      <Loaded query={day}>
        {(range) => (
          <>
            <Typography>{`Logged ${hours(range.days[0]?.loggedMinutes ?? 0)} of ${hours(range.days[0]?.expectedMinutes ?? 0)} expected`}</Typography>
            <DataTable
              label="Work logs"
              rows={range.logs}
              columns={[
                ['Project', (log) => log.projectName],
                ['Task', (log) => log.taskKey ?? '—'],
                ['Activity', (log) => log.activityName],
                ['Time', (log) => hours(log.minutes)],
                ['Note', (log) => log.note],
              ]}
              actions={(log) => (
                <>
                  <Button size="small" onClick={() => setEditing(log)}>
                    Edit
                  </Button>
                  <ActButton
                    label="Delete"
                    call={{ path: `/worklogs/${log.id}`, method: 'DELETE' }}
                  />
                </>
              )}
            />
          </>
        )}
      </Loaded>
      {editing !== null && (
        <LogDialog
          date={date}
          {...(editing === 'new' ? {} : { log: editing })}
          onClose={() => setEditing(null)}
        />
      )}
    </Page>
  );
}
