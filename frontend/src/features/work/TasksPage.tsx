import { Button, Chip, Link as MuiLink, Stack } from '@mui/material';
import { useState } from 'react';
import { Link } from 'react-router';
import { useApi } from './data';
import { DataTable, type Column } from './DataTable';
import { Input } from './Input';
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
  [
    'Actual / estimate',
    (task) => `${String(task.actualHours)} / ${String(task.estimateHours ?? '—')}`,
  ],
  ['Due', (task) => task.dueDate ?? '—'],
];

const mineField = {
  name: 'mine',
  label: 'Assignee',
  type: 'select' as const,
  options: [{ value: 'me', label: 'Me' }],
};

const statusField = {
  name: 'status',
  label: 'Status',
  type: 'select' as const,
  options: choices(statuses),
};

function TaskList(): React.JSX.Element {
  const [mine, setMine] = useState('');
  const [status, setStatus] = useState('');
  const tasks = useApi<Task[]>(`/tasks?mine=${String(mine === 'me')}&status=${status}`);
  return (
    <>
      <Stack direction="row" spacing={2}>
        <Input field={mineField} value={mine} onChange={setMine} />
        <Input field={statusField} value={status} onChange={setStatus} />
      </Stack>
      <Loaded query={tasks}>
        {(rows) => <DataTable label="Tasks" rows={rows} columns={columns} />}
      </Loaded>
    </>
  );
}

export function TasksPage(): React.JSX.Element {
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
    <Page title="Tasks" actions={add}>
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
