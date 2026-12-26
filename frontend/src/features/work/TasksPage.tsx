import { Button, Chip, Link as MuiLink, Stack, Typography, Paper } from '@mui/material';
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import {
  ActButton,
  AskButton,
  DataTable,
  EntityDialog,
  Input,
  Loaded,
  Page,
  toBody,
  useApi,
  useLookup,
  type Field,
  type Values,
} from './kit';

interface Task {
  id: string;
  key: string;
  projectId: string;
  projectName: string;
  title: string;
  description: string | null;
  priority: string;
  status: string;
  estimateHours: number | null;
  actualHours: number;
  dueDate: string | null;
  assigneeId: string | null;
  assigneeName: string | null;
  allowedStatuses: string[];
  comments: { author: string; text: string; atUtc: string }[];
}

const choices = (values: string[]) =>
  values.map((value) => ({ value, label: value.replace('_', ' ') }));
const statuses = ['TODO', 'IN_PROGRESS', 'BLOCKED', 'IN_REVIEW', 'COMPLETED', 'CANCELLED'];

function TaskDialog(props: { task?: Task; onClose: () => void }): React.JSX.Element {
  const { task } = props;
  const [projectId, setProjectId] = useState(task?.projectId ?? '');
  const projects = useLookup('projects');
  const members = useLookup('members', projectId, projectId !== '');
  const fields: Field[] = [
    ...(task
      ? []
      : [
          {
            name: 'projectId',
            label: 'Project',
            type: 'select' as const,
            options: projects,
            required: true,
          },
        ]),
    { name: 'title', label: 'Title', required: true },
    { name: 'description', label: 'Description', type: 'multiline' },
    {
      name: 'priority',
      label: 'Priority',
      type: 'select',
      options: choices(['LOW', 'MEDIUM', 'HIGH', 'CRITICAL']),
    },
    { name: 'assigneeId', label: 'Assignee', type: 'select', options: members },
    { name: 'estimateHours', label: 'Estimate (hours)', type: 'number' },
    { name: 'dueDate', label: 'Due date', type: 'date' },
  ];
  const initial: Values = task
    ? {
        title: task.title,
        description: task.description ?? '',
        priority: task.priority,
        assigneeId: task.assigneeId ?? '',
        estimateHours: task.estimateHours?.toString() ?? '',
        dueDate: task.dueDate ?? '',
      }
    : { priority: 'MEDIUM' };
  return (
    <EntityDialog
      title={task ? `Edit ${task.key}` : 'New task'}
      fields={fields}
      initial={initial}
      onChange={(values) => setProjectId(values['projectId'] ?? projectId)}
      call={(values) => ({
        path: task ? `/tasks/${task.id}` : '/tasks',
        method: task ? 'PUT' : 'POST',
        body: toBody(values),
      })}
      onClose={props.onClose}
    />
  );
}

export function TasksPage(): React.JSX.Element {
  const [mine, setMine] = useState('');
  const [status, setStatus] = useState('');
  const [isNew, setIsNew] = useState(false);
  const tasks = useApi<Task[]>(`/tasks?mine=${mine === 'me'}&status=${status}`);
  return (
    <Page
      title="Tasks"
      actions={
        <Button variant="contained" onClick={() => setIsNew(true)}>
          New task
        </Button>
      }
    >
      <Stack direction="row" spacing={2}>
        <Input
          field={{
            name: 'mine',
            label: 'Assignee',
            type: 'select',
            options: [{ value: 'me', label: 'Me' }],
          }}
          value={mine}
          onChange={setMine}
        />
        <Input
          field={{ name: 'status', label: 'Status', type: 'select', options: choices(statuses) }}
          value={status}
          onChange={setStatus}
        />
      </Stack>
      <Loaded query={tasks}>
        {(rows) => (
          <DataTable
            label="Tasks"
            rows={rows}
            columns={[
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
              ['Status', (task) => <Chip size="small" label={task.status.replace('_', ' ')} />],
              ['Priority', (task) => task.priority],
              ['Assignee', (task) => task.assigneeName ?? '—'],
              ['Actual / estimate', (task) => `${task.actualHours} / ${task.estimateHours ?? '—'}`],
              ['Due', (task) => task.dueDate ?? '—'],
            ]}
          />
        )}
      </Loaded>
      {isNew && <TaskDialog onClose={() => setIsNew(false)} />}
    </Page>
  );
}

function Details({ task }: { task: Task }): React.JSX.Element {
  const [isEditing, setIsEditing] = useState(false);
  const moves = task.allowedStatuses.map((to) => {
    const label = `Move to ${to.replace('_', ' ')}`;
    const path = `/tasks/${task.id}/status`;
    const needsReason =
      to === 'CANCELLED' || task.status === 'COMPLETED' || task.status === 'CANCELLED';
    return needsReason ? (
      <AskButton
        key={to}
        label={label}
        fields={[{ name: 'reason', label: 'Reason', required: true }]}
        call={(values) => ({
          path,
          method: 'POST',
          body: { toStatus: to, reason: values['reason'] },
        })}
      />
    ) : (
      <ActButton key={to} label={label} call={{ path, method: 'POST', body: { toStatus: to } }} />
    );
  });
  return (
    <Page
      title={`${task.key} ${task.title}`}
      actions={<Button onClick={() => setIsEditing(true)}>Edit</Button>}
    >
      <Paper variant="outlined" sx={{ p: 2 }}>
        <Typography>{`${task.projectName} · ${task.status.replace('_', ' ')} · ${task.priority} · ${task.assigneeName ?? 'Unassigned'}`}</Typography>
        <Typography color="text.secondary">{`Logged ${task.actualHours} h of ${task.estimateHours ?? '—'} h · Due ${task.dueDate ?? '—'}`}</Typography>
        <Typography sx={{ mt: 2, whiteSpace: 'pre-wrap' }}>{task.description}</Typography>
        <Stack direction="row" spacing={1} useFlexGap sx={{ mt: 2, flexWrap: 'wrap' }}>
          {moves}
        </Stack>
      </Paper>
      <Stack spacing={1}>
        <Typography variant="h6">Comments</Typography>
        {task.comments.map((comment) => (
          <Typography key={comment.atUtc}>{`${comment.author}: ${comment.text}`}</Typography>
        ))}
        <AskButton
          label="Add comment"
          fields={[{ name: 'text', label: 'Comment', type: 'multiline', required: true }]}
          call={(values) => ({ path: `/tasks/${task.id}/comments`, method: 'POST', body: values })}
        />
      </Stack>
      {isEditing && <TaskDialog task={task} onClose={() => setIsEditing(false)} />}
    </Page>
  );
}

export function TaskPage(): React.JSX.Element {
  const { taskId = '' } = useParams();
  const task = useApi<Task>(`/tasks/${taskId}`);
  return <Loaded query={task}>{(data) => <Details task={data} />}</Loaded>;
}
