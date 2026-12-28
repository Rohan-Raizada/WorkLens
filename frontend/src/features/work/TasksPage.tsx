import { Button, Chip, Link as MuiLink, Stack } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Input, type Field } from './Input';
import { Loaded, Page } from './kit';
import { TaskDialog } from './TaskDialog';
import { choices, statuses, statusLabel, type Task } from './tasks';

const columns: Column<Task>[] = [
  [
    'Key',
    (task) => (
      <MuiLink component={Link} to={`/tasks/${task.id}`}>
        {task.key}
      </MuiLink>
    ),
  ],
  ['Title', (task) => task.title],
  ['Project', (task) => task.projectName],
  ['Status', (task) => <Chip size="small" label={statusLabel(task.status)} />],
  ['Priority', (task) => task.priority],
  ['Assignee', (task) => task.assigneeName ?? '—'],
  ['Due', (task) => task.dueDate ?? '—'],
];

/** "Me", then everyone who has a task in the list. */
function assigneeField(tasks: readonly Task[]): Field {
  const names = [...new Set(tasks.flatMap((task) => task.assigneeName ?? []))].sort((a, b) =>
    a.localeCompare(b),
  );
  return {
    name: 'assignee',
    label: 'Assignee',
    type: 'select' as const,
    options: [{ value: 'me', label: 'Me' }, ...names.map((name) => ({ value: name, label: name }))],
  };
}

const statusField = {
  name: 'status',
  label: 'Status',
  type: 'select' as const,
  options: choices(statuses),
};

function TaskList(): React.JSX.Element {
  const [assignee, setAssignee] = useState('');
  const [status, setStatus] = useState('');
  const everyone = useApi<Task[]>(`/tasks?mine=false&status=${status}`);
  const tasks = useApi<Task[]>(`/tasks?mine=${String(assignee === 'me')}&status=${status}`);
  const isNamed = assignee !== '' && assignee !== 'me';
  return (
    <>
      <Stack direction="row" spacing={2}>
        <Input field={assigneeField(everyone.data ?? [])} value={assignee} onChange={setAssignee} />
        <Input field={statusField} value={status} onChange={setStatus} />
      </Stack>
      <Loaded query={tasks}>
        {(rows) => (
          <DataTable
            label="Tasks"
            rows={isNamed ? rows.filter((task) => task.assigneeName === assignee) : rows}
            columns={columns}
          />
        )}
      </Loaded>
    </>
  );
}

export function TasksPage({ canManage }: { canManage: boolean }): React.JSX.Element {
  const [isNew, setIsNew] = useState(false);
  const add = (
    <Button
      variant="contained"
      onClick={() => {
        setIsNew(true);
      }}
    >
      New task
    </Button>
  );
  return (
    <Page title="Tasks" actions={canManage && add}>
      <TaskList />
      {isNew && (
        <TaskDialog
          onClose={() => {
            setIsNew(false);
          }}
        />
      )}
    </Page>
  );
}
