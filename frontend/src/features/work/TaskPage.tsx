import { Button, Paper, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { useParams } from 'react-router';
import { useApi } from './data';
import { ActButton, AskButton, Loaded, Page } from './kit';
import { TaskDialog } from './TaskDialog';
import { statusLabel, type Task } from './tasks';
import { TaskTrail } from './TaskTrail';

function Move({ task, to }: { task: Task; to: string }): React.JSX.Element {
  const label = `Move to ${statusLabel(to)}`;
  const path = `/tasks/${task.id}/status`;
  const needsReason =
    to === 'CANCELLED' || task.status === 'COMPLETED' || task.status === 'CANCELLED';
  if (!needsReason) {
    return <ActButton label={label} call={{ path, method: 'POST', body: { toStatus: to } }} />;
  }
  return (
    <AskButton
      label={label}
      fields={[{ name: 'reason', label: 'Reason', required: true }]}
      call={(values) => ({
        path,
        method: 'POST',
        body: { toStatus: to, reason: values['reason'] },
      })}
    />
  );
}

function Summary({ task }: { task: Task }): React.JSX.Element {
  const assignee = task.assigneeName ?? 'Unassigned';
  return (
    <Paper variant="outlined" sx={{ p: 2 }}>
      <Typography>
        {`${task.projectName} · ${statusLabel(task.status)} · ${task.priority} · ${assignee}`}
      </Typography>
      <Typography color="text.secondary">
        {`Logged ${String(task.actualHours)} h of ${String(task.estimateHours ?? '—')} h · Due ${task.dueDate ?? '—'}`}
      </Typography>
      <Typography sx={{ mt: 2, whiteSpace: 'pre-wrap' }}>{task.description}</Typography>
      <Stack direction="row" spacing={1} useFlexGap sx={{ mt: 2, flexWrap: 'wrap' }}>
        {task.allowedStatuses.map((to) => (
          <Move key={to} task={task} to={to} />
        ))}
      </Stack>
    </Paper>
  );
}

function Comments({ task }: { task: Task }): React.JSX.Element {
  return (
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
  );
}

function Details({ task }: { task: Task }): React.JSX.Element {
  const [isEditing, setIsEditing] = useState(false);
  const edit = (
    <Button
      onClick={() => {
        setIsEditing(true);
      }}
    >
      Edit
    </Button>
  );
  return (
    <Page title={`${task.key} ${task.title}`} actions={edit}>
      <Summary task={task} />
      <Comments task={task} />
      <TaskTrail task={task} />
      {isEditing && (
        <TaskDialog
          task={task}
          onClose={() => {
            setIsEditing(false);
          }}
        />
      )}
    </Page>
  );
}

export function TaskPage(): React.JSX.Element {
  const { taskId = '' } = useParams();
  const task = useApi<Task>(`/tasks/${taskId}`);
  return <Loaded query={task}>{(data) => <Details task={data} />}</Loaded>;
}
