import { Box, Button, Paper, Stack, Typography } from '@mui/material';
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
      fields={[{ name: 'reason', maxLength: 500, label: 'Reason', required: true }]}
      call={(values) => ({
        path,
        method: 'POST',
        body: { toStatus: to, reason: values['reason'] },
      })}
    />
  );
}

function Fact({ name, value }: { name: string; value: string }): React.JSX.Element {
  return (
    <div>
      <Typography variant="caption" color="text.secondary">
        {name}
      </Typography>
      <Typography>{value}</Typography>
    </div>
  );
}

const factGrid = {
  display: 'grid',
  gap: 2,
  gridTemplateColumns: 'repeat(auto-fill, minmax(150px, 1fr))',
} as const;

function Facts({ task }: { task: Task }): React.JSX.Element {
  const estimate = task.estimateHours === null ? '—' : `${String(task.estimateHours)} h`;
  return (
    <Box sx={factGrid}>
      <Fact name="Project" value={task.projectName} />
      <Fact name="Status" value={statusLabel(task.status)} />
      <Fact name="Priority" value={task.priority} />
      <Fact name="Assignee" value={task.assigneeName ?? 'Unassigned'} />
      <Fact name="Logged" value={`${String(task.actualHours)} h`} />
      <Fact name="Estimate" value={estimate} />
      <Fact name="Due date" value={task.dueDate ?? '—'} />
    </Box>
  );
}

function Summary({ task }: { task: Task }): React.JSX.Element {
  return (
    <Paper variant="outlined" sx={{ p: 2 }}>
      <Facts task={task} />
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
        fields={[
          { name: 'text', maxLength: 2000, label: 'Comment', type: 'multiline', required: true },
        ]}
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
